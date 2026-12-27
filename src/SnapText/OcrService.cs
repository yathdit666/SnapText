using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Net;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SnapText;

public sealed class OcrException : Exception
{
    public HttpStatusCode? StatusCode { get; }

    public OcrException(string message, HttpStatusCode? statusCode = null, Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
    }
}

public sealed class OcrService : IDisposable
{
    private const int ExifOrientationId = 0x0112;
    private const int MaxDimension = 2048;
    private const int SmallCropHeightThreshold = 48;
    private const int MediumCropHeightThreshold = 96;
    private const int PngMaxPixelArea = 750_000;
    private const int PngMaxBytes = 900_000;
    private const long JpegQuality = 90L;

    public const string DefaultSystemPrompt =
        """
        You are a high-precision verbatim OCR transcription engine. Extract all recognizable text from the provided image accurately.

        Strict rules:
        1. Output ONLY the recognized raw text. Do NOT add explanations, greetings, translations, outer quotes, or Markdown code fences (no ```).
        2. If the image is rotated (90°, 180°, or 270°), mentally orient it upright first and inspect every character and symbol carefully in upright top-to-bottom, left-to-right order.
        3. Preserve original line breaks, letter case, punctuation, operators, and exact spacing in commands, code, paths, or URLs.
        4. STRICT SYMBOL & REGEX FIDELITY (CRITICAL): Inside regular expressions, brackets, quotes, formulas, or symbol sequences (such as [ ] ( ) { } ^ $ + * ? . / \ | # ; : ' " - _ =), transcribe EVERY individual symbol, delimiter, space inside brackets (e.g., [ ]), and command separator (e.g., ;) 100% literally stroke-by-stroke as written. NEVER rewrite, merge, simplify, or "fix" regular expressions or code syntax based on common programming conventions, even if the handwritten expression looks unusual or syntactically imperfect.
        5. For handwritten notes: ignore heavily crossed-out or scribbled-over mistakes, and insert interlinear corrections written above or beside a line into their intended position. Use lexical context ONLY to disambiguate similar-looking letters inside ordinary words or standard filenames/paths (e.g., 'a' vs 'o' in data.txt, 'w' vs 'u' in passwd)—NEVER to alter symbols, operators, flags, or regex patterns.
        6. If there is genuinely no recognizable text in the image, output exact token: [EMPTY]
        """;

    private const string DefaultUserPrompt =
        "Transcribe all text in this image verbatim following the system rules (output raw text only, or [EMPTY] if blank):";

    private readonly HttpClient _httpClient;
    private readonly bool _ownsHttpClient;
    private bool _disposed;

    public OcrService(HttpClient? httpClient = null)
    {
        if (httpClient is not null)
        {
            _httpClient = httpClient;
            _ownsHttpClient = false;
        }
        else
        {
            var handler = new SocketsHttpHandler
            {
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                ConnectTimeout = TimeSpan.FromSeconds(15),
                AutomaticDecompression = DecompressionMethods.All,
            };
            _httpClient = new HttpClient(handler)
            {
                Timeout = Timeout.InfiniteTimeSpan, // Per-request CTS enforces config.TimeoutSeconds
            };
            _ownsHttpClient = true;
        }
    }

    public async Task<string> RecognizeAsync(
        Bitmap cropBitmap,
        AppConfig config,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(cropBitmap);
        ArgumentNullException.ThrowIfNull(config);

        var apiKey = config.GetEffectiveApiKey(out _);
        if (config.RequiresApiKey() && string.IsNullOrWhiteSpace(apiKey))
        {
            throw new OcrException(Strings.ErrorMissingApiKey);
        }

        var endpoint = BuildChatCompletionsUri(config.GetEffectiveApiBaseUrl());
        var model = config.GetEffectiveModel();

        string dataUrl;
        using (var prepared = PrepareBitmapForVlm(cropBitmap))
        {
            dataUrl = EncodeAsDataUrl(prepared);
        }

        var timeoutSec = Math.Clamp(config.TimeoutSeconds, 5, 180);
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(timeoutSec));

        var isDeepSeek = IsDeepSeekEndpoint(endpoint, model);
        var payloadJson = BuildRequestJson(
            model: model,
            dataUrl: dataUrl,
            config: config,
            includeDeepSeekThinking: isDeepSeek,
            includeImageDetail: !string.IsNullOrWhiteSpace(config.ImageDetail));

        try
        {
            var (status, responseBody) = await SendChatCompletionAsync(
                endpoint,
                apiKey,
                payloadJson,
                timeoutCts.Token).ConfigureAwait(false);

            // Fallback retry for strict OpenAI-compatible servers (e.g., local proxies/vLLM) that reject optional fields
            if (status == HttpStatusCode.BadRequest &&
                (isDeepSeek || !string.IsNullOrWhiteSpace(config.ImageDetail)) &&
                !LooksLikeUnsupportedVisionModelError(responseBody))
            {
                var minimalJson = BuildRequestJson(
                    model: model,
                    dataUrl: dataUrl,
                    config: config,
                    includeDeepSeekThinking: false,
                    includeImageDetail: false);

                (status, responseBody) = await SendChatCompletionAsync(
                    endpoint,
                    apiKey,
                    minimalJson,
                    timeoutCts.Token).ConfigureAwait(false);
            }

            if ((int)status < 200 || (int)status >= 300)
            {
                throw CreateApiException(status, responseBody, endpoint, model);
            }

            var rawContent = ExtractAssistantContent(responseBody);
            return TextPostProcessor.ProcessVlmOutput(rawContent);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new OcrException(Strings.ErrorRequestTimeout(timeoutSec));
        }
        catch (HttpRequestException ex)
        {
            throw new OcrException(Strings.ErrorNetworkFailure(ex.Message), ex.StatusCode, ex);
        }
    }

    internal static Uri BuildChatCompletionsUri(string apiBaseUrl)
    {
        var raw = string.IsNullOrWhiteSpace(apiBaseUrl)
            ? VlmPresets.DefaultApiBaseUrl
            : apiBaseUrl.Trim();

        raw = raw.TrimEnd('/');

        if (!raw.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !raw.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            raw = "https://" + raw;
        }

        if (!Uri.TryCreate(raw, UriKind.Absolute, out var baseUri))
        {
            throw new OcrException(Strings.ErrorInvalidBaseUrl(apiBaseUrl));
        }

        var path = baseUri.AbsolutePath.TrimEnd('/');
        if (path.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase))
        {
            return baseUri;
        }

        string finalUrl;
        if (string.IsNullOrEmpty(path))
        {
            // DeepSeek uses /chat/completions at root (and /v1/chat/completions); standard OpenAI root needs /v1/chat/completions
            finalUrl = baseUri.Host.Contains("deepseek.com", StringComparison.OrdinalIgnoreCase)
                ? $"{raw}/chat/completions"
                : $"{raw}/v1/chat/completions";
        }
        else
        {
            finalUrl = $"{raw}/chat/completions";
        }

        return new Uri(finalUrl, UriKind.Absolute);
    }

    internal static Bitmap PrepareBitmapForVlm(Bitmap source)
    {
        ArgumentNullException.ThrowIfNull(source);

        using var oriented = NormalizeExifOrientationIfNeeded(source);
        var active = oriented ?? source;

        var srcW = Math.Max(1, active.Width);
        var srcH = Math.Max(1, active.Height);

        var scale = 1.0;
        var pad = 0;

        if (srcH < SmallCropHeightThreshold || srcW < SmallCropHeightThreshold)
        {
            scale = srcH < 28 ? 3.0 : 2.0;
            var maxAllowedScale = (double)(MaxDimension - 24) / Math.Max(srcW, srcH);
            scale = Math.Max(1.0, Math.Min(scale, maxAllowedScale));
            pad = 12;
        }
        else if (Math.Max(srcW, srcH) > MaxDimension)
        {
            scale = (double)MaxDimension / Math.Max(srcW, srcH);
            pad = 0;
        }
        else if (srcH < MediumCropHeightThreshold)
        {
            pad = 8;
        }

        var scaledW = Math.Max(1, (int)Math.Round(srcW * scale));
        var scaledH = Math.Max(1, (int)Math.Round(srcH * scale));
        var outW = scaledW + pad * 2;
        var outH = scaledH + pad * 2;

        var bgColor = EstimateEdgeBackgroundColor(active);
        var output = new Bitmap(outW, outH, PixelFormat.Format24bppRgb);
        try
        {
            using var g = Graphics.FromImage(output);
            g.Clear(bgColor);
            g.CompositingMode = CompositingMode.SourceOver;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            g.DrawImage(
                active,
                new Rectangle(pad, pad, scaledW, scaledH),
                new Rectangle(0, 0, srcW, srcH),
                GraphicsUnit.Pixel);

            return output;
        }
        catch
        {
            output.Dispose();
            throw;
        }
    }

    internal static string EncodeAsDataUrl(Bitmap bitmap)
    {
        ArgumentNullException.ThrowIfNull(bitmap);

        var area = (long)bitmap.Width * bitmap.Height;
        if (area <= PngMaxPixelArea)
        {
            using var pngStream = new MemoryStream();
            bitmap.Save(pngStream, ImageFormat.Png);
            if (pngStream.Length <= PngMaxBytes)
            {
                return "data:image/png;base64," + Convert.ToBase64String(pngStream.GetBuffer(), 0, (int)pngStream.Length);
            }
        }

        using var jpegStream = new MemoryStream();
        var jpegCodec = GetJpegCodec();
        if (jpegCodec is not null)
        {
            using var encoderParams = new EncoderParameters(1);
            encoderParams.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, JpegQuality);
            bitmap.Save(jpegStream, jpegCodec, encoderParams);
        }
        else
        {
            bitmap.Save(jpegStream, ImageFormat.Jpeg);
        }

        return "data:image/jpeg;base64," + Convert.ToBase64String(jpegStream.GetBuffer(), 0, (int)jpegStream.Length);
    }

    internal static Bitmap? NormalizeExifOrientationIfNeeded(Bitmap source)
    {
        try
        {
            if (Array.IndexOf(source.PropertyIdList, ExifOrientationId) < 0)
            {
                return null;
            }

            var item = source.GetPropertyItem(ExifOrientationId);
            if (item?.Value is not { Length: >= 2 })
            {
                return null;
            }

            var orientation = item.Value[0];
            var flip = orientation switch
            {
                2 => RotateFlipType.RotateNoneFlipX,
                3 => RotateFlipType.Rotate180FlipNone,
                4 => RotateFlipType.Rotate180FlipX,
                5 => RotateFlipType.Rotate90FlipX,
                6 => RotateFlipType.Rotate90FlipNone,
                7 => RotateFlipType.Rotate270FlipX,
                8 => RotateFlipType.Rotate270FlipNone,
                _ => RotateFlipType.RotateNoneFlipNone,
            };

            if (flip == RotateFlipType.RotateNoneFlipNone)
            {
                return null;
            }

            var copy = new Bitmap(source);
            try
            {
                copy.RemovePropertyItem(ExifOrientationId);
            }
            catch
            {
                // Non-fatal if metadata stripping fails on clone
            }

            copy.RotateFlip(flip);
            return copy;
        }
        catch
        {
            return null;
        }
    }

    internal static Color EstimateEdgeBackgroundColor(Bitmap bmp)
    {
        if (bmp.Width <= 0 || bmp.Height <= 0)
        {
            return Color.White;
        }

        var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
        var data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var stride = Math.Abs(data.Stride);
            var totalBytes = stride * bmp.Height;
            var buffer = new byte[totalBytes];
            Marshal.Copy(data.Scan0, buffer, 0, totalBytes);

            var rs = new List<byte>(140);
            var gs = new List<byte>(140);
            var bs = new List<byte>(140);

            var stepX = Math.Max(1, bmp.Width / 32);
            var stepY = Math.Max(1, bmp.Height / 32);

            for (var x = 0; x < bmp.Width; x += stepX)
            {
                SamplePixel(buffer, stride, x, 0, rs, gs, bs);
                if (bmp.Height > 1)
                {
                    SamplePixel(buffer, stride, x, bmp.Height - 1, rs, gs, bs);
                }
            }

            for (var y = 1; y < bmp.Height - 1; y += stepY)
            {
                SamplePixel(buffer, stride, 0, y, rs, gs, bs);
                if (bmp.Width > 1)
                {
                    SamplePixel(buffer, stride, bmp.Width - 1, y, rs, gs, bs);
                }
            }

            if (rs.Count == 0)
            {
                return Color.White;
            }

            rs.Sort();
            gs.Sort();
            bs.Sort();
            var mid = rs.Count / 2;
            return Color.FromArgb(255, rs[mid], gs[mid], bs[mid]);
        }
        finally
        {
            bmp.UnlockBits(data);
        }
    }

    private static void SamplePixel(byte[] buffer, int stride, int x, int y, List<byte> rs, List<byte> gs, List<byte> bs)
    {
        var idx = y * stride + x * 4;
        if (idx + 3 >= buffer.Length)
        {
            return;
        }

        var b = buffer[idx];
        var g = buffer[idx + 1];
        var r = buffer[idx + 2];
        var a = buffer[idx + 3];

        if (a < 128)
        {
            rs.Add(255);
            gs.Add(255);
            bs.Add(255);
        }
        else
        {
            rs.Add(r);
            gs.Add(g);
            bs.Add(b);
        }
    }

    private static ImageCodecInfo? GetJpegCodec()
    {
        foreach (var codec in ImageCodecInfo.GetImageEncoders())
        {
            if (codec.FormatID == ImageFormat.Jpeg.Guid)
            {
                return codec;
            }
        }

        return null;
    }

    private static bool IsDeepSeekEndpoint(Uri endpoint, string model) =>
        endpoint.Host.Contains("deepseek.com", StringComparison.OrdinalIgnoreCase) ||
        model.StartsWith("deepseek-flash", StringComparison.OrdinalIgnoreCase);

    private static string BuildRequestJson(
        string model,
        string dataUrl,
        AppConfig config,
        bool includeDeepSeekThinking,
        bool includeImageDetail)
    {
        var systemPrompt = string.IsNullOrWhiteSpace(config.CustomPrompt)
            ? DefaultSystemPrompt
            : config.CustomPrompt.Trim();

        var imageUrlObj = new JsonObject
        {
            ["url"] = dataUrl,
        };
        if (includeImageDetail && !string.IsNullOrWhiteSpace(config.ImageDetail))
        {
            imageUrlObj["detail"] = config.ImageDetail.Trim();
        }

        var root = new JsonObject
        {
            ["model"] = model,
            ["messages"] = new JsonArray
            {
                new JsonObject
                {
                    ["role"] = "system",
                    ["content"] = systemPrompt,
                },
                new JsonObject
                {
                    ["role"] = "user",
                    ["content"] = new JsonArray
                    {
                        new JsonObject
                        {
                            ["type"] = "image_url",
                            ["image_url"] = imageUrlObj,
                        },
                        new JsonObject
                        {
                            ["type"] = "text",
                            ["text"] = DefaultUserPrompt,
                        },
                    },
                },
            },
        };

        if (includeDeepSeekThinking)
        {
            root["thinking"] = new JsonObject
            {
                ["type"] = config.EnableThinking ? "enabled" : "disabled",
            };
            if (!config.EnableThinking)
            {
                root["temperature"] = 0.0;
            }
        }
        else
        {
            root["temperature"] = 0.0;
        }

        return root.ToJsonString();
    }

    private async Task<(HttpStatusCode Status, string Body)> SendChatCompletionAsync(
        Uri endpoint,
        string apiKey,
        string payloadJson,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(payloadJson, Encoding.UTF8, "application/json"),
        };

        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        }

        using var response = await _httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken).ConfigureAwait(false);

        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        return (response.StatusCode, body);
    }

    internal static string ExtractAssistantContent(string responseJson)
    {
        if (string.IsNullOrWhiteSpace(responseJson))
        {
            throw new OcrException(Strings.ErrorInvalidApiResponse("Empty response body."));
        }

        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(responseJson);
        }
        catch (JsonException ex)
        {
            throw new OcrException(Strings.ErrorInvalidApiResponse(ex.Message), innerException: ex);
        }

        using (doc)
        {
            var root = doc.RootElement;
            if (!root.TryGetProperty("choices", out var choices) ||
                choices.ValueKind != JsonValueKind.Array ||
                choices.GetArrayLength() == 0)
            {
                var apiErr = TryExtractApiErrorMessage(responseJson);
                throw new OcrException(Strings.ErrorInvalidApiResponse(apiErr ?? "Missing choices array."));
            }

            var firstChoice = choices[0];
            if (!firstChoice.TryGetProperty("message", out var message))
            {
                throw new OcrException(Strings.ErrorInvalidApiResponse("Missing message field."));
            }

            if (!message.TryGetProperty("content", out var content))
            {
                return string.Empty;
            }

            if (content.ValueKind == JsonValueKind.String)
            {
                return content.GetString() ?? string.Empty;
            }

            if (content.ValueKind == JsonValueKind.Array)
            {
                var sb = new StringBuilder();
                foreach (var part in content.EnumerateArray())
                {
                    if (part.ValueKind == JsonValueKind.Object &&
                        part.TryGetProperty("text", out var textProp) &&
                        textProp.ValueKind == JsonValueKind.String)
                    {
                        sb.Append(textProp.GetString());
                    }
                }

                return sb.ToString();
            }

            return string.Empty;
        }
    }

    private static bool LooksLikeUnsupportedVisionModelError(string responseBody) =>
        responseBody.Contains("image", StringComparison.OrdinalIgnoreCase) &&
        (responseBody.Contains("not support", StringComparison.OrdinalIgnoreCase) ||
         responseBody.Contains("unsupported", StringComparison.OrdinalIgnoreCase) ||
         responseBody.Contains("model", StringComparison.OrdinalIgnoreCase));

    private static OcrException CreateApiException(
        HttpStatusCode status,
        string responseBody,
        Uri endpoint,
        string model)
    {
        var apiMessage = TryExtractApiErrorMessage(responseBody);

        if (status == HttpStatusCode.Unauthorized)
        {
            return new OcrException(Strings.ErrorUnauthorized(apiMessage), status);
        }

        if ((int)status == 402)
        {
            return new OcrException(Strings.ErrorInsufficientBalance(apiMessage), status);
        }

        if (status == HttpStatusCode.BadRequest &&
            endpoint.Host.Contains("deepseek.com", StringComparison.OrdinalIgnoreCase) &&
            !model.Equals("deepseek-flash", StringComparison.OrdinalIgnoreCase))
        {
            return new OcrException(Strings.ErrorDeepSeekModelHint(model, apiMessage), status);
        }

        var detail = string.IsNullOrWhiteSpace(apiMessage)
            ? TruncateForDisplay(responseBody, 180)
            : apiMessage;

        return new OcrException(Strings.ErrorApiStatus((int)status, detail), status);
    }

    internal static string? TryExtractApiErrorMessage(string responseBody)
    {
        if (string.IsNullOrWhiteSpace(responseBody))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(responseBody);
            var root = doc.RootElement;
            if (root.TryGetProperty("error", out var err))
            {
                if (err.ValueKind == JsonValueKind.String)
                {
                    return err.GetString();
                }

                if (err.ValueKind == JsonValueKind.Object &&
                    err.TryGetProperty("message", out var msg) &&
                    msg.ValueKind == JsonValueKind.String)
                {
                    return msg.GetString();
                }
            }

            if (root.TryGetProperty("message", out var rootMsg) &&
                rootMsg.ValueKind == JsonValueKind.String)
            {
                return rootMsg.GetString();
            }
        }
        catch
        {
            // Ignore malformed JSON error payload
        }

        return null;
    }

    private static string TruncateForDisplay(string text, int maxLen)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "Unknown error";
        }

        var singleLine = text.Replace("\r", " ").Replace("\n", " ").Trim();
        return singleLine.Length <= maxLen ? singleLine : string.Concat(singleLine.AsSpan(0, maxLen), "…");
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_ownsHttpClient)
        {
            _httpClient.Dispose();
        }
    }
}
