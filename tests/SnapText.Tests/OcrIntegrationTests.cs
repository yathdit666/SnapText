using System.Drawing;
using System.Drawing.Imaging;
using System.Net;
using System.Text;
using System.Text.Json;

namespace SnapText.Tests;

public sealed class OcrIntegrationTests
{
    [Theory]
    [InlineData("https://api.deepseek.com", "https://api.deepseek.com/chat/completions")]
    [InlineData("https://api.deepseek.com/", "https://api.deepseek.com/chat/completions")]
    [InlineData("https://api.deepseek.com/v1", "https://api.deepseek.com/v1/chat/completions")]
    [InlineData("https://dashscope.aliyuncs.com/compatible-mode/v1", "https://dashscope.aliyuncs.com/compatible-mode/v1/chat/completions")]
    [InlineData("https://api.openai.com", "https://api.openai.com/v1/chat/completions")]
    [InlineData("https://api.openai.com/v1", "https://api.openai.com/v1/chat/completions")]
    [InlineData("http://localhost:11434/v1", "http://localhost:11434/v1/chat/completions")]
    [InlineData("https://example.com/custom/chat/completions", "https://example.com/custom/chat/completions")]
    public void BuildChatCompletionsUri_ResolvesProviderEndpointsCorrectly(string input, string expected)
    {
        var actual = OcrService.BuildChatCompletionsUri(input);
        Assert.Equal(expected, actual.ToString());
    }

    [Fact]
    public void PrepareBitmapForVlm_UpscalesSmallCropAndDownscalesOversizedPhoto()
    {
        // 1. Small 22px tall UI crop -> upscaled 3x + 24px padding
        using (var tiny = SyntheticImage.RenderSingleLine(
            "xK71I0Oq",
            fontSize: 13f,
            background: Color.FromArgb(15, 23, 42),
            foreground: Color.FromArgb(241, 245, 249),
            padX: 4,
            padY: 3))
        {
            Assert.True(tiny.Height < 28);
            using var preparedTiny = OcrService.PrepareBitmapForVlm(tiny);
            Assert.True(preparedTiny.Height > tiny.Height * 2);

            // Corner padding should match the dark background color
            var corner = preparedTiny.GetPixel(2, 2);
            Assert.InRange(corner.R, 10, 25);
            Assert.InRange(corner.G, 18, 30);

            var dataUrl = OcrService.EncodeAsDataUrl(preparedTiny);
            Assert.StartsWith("data:image/png;base64,", dataUrl, StringComparison.Ordinal);
        }

        // 2. Oversized 3000x2000 photo -> max side clamped to 2048px and encoded as JPEG
        using (var huge = new Bitmap(3000, 2000, PixelFormat.Format24bppRgb))
        {
            using var preparedHuge = OcrService.PrepareBitmapForVlm(huge);
            Assert.Equal(2048, preparedHuge.Width);
            Assert.Equal(1365, preparedHuge.Height);

            var dataUrl = OcrService.EncodeAsDataUrl(preparedHuge);
            Assert.StartsWith("data:image/jpeg;base64,", dataUrl, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task RecognizeAsync_DeepSeekFlash_SendsExpectedMultimodalPayloadAndCleansResponse()
    {
        HttpRequestMessage? capturedReq = null;
        string? capturedBody = null;

        const string expectedCommands =
            "1. chmod -u +x run.sh ; ln -s data.txt data-link.txt\n" +
            "2. find /var/log -type f -name \"*.log\" -size -7\n" +
            "3. cut -d ':' -f 7 /etc/passwd | wc -l | sort -n\n" +
            "4. grep -En \"WARN*|      \" server.log\n" +
            "5. sudo usermod -aG dev tom | tar -czvf tom-backup.tar.gz /home/tom";

        var handler = new StubHttpMessageHandler(async (req, ct) =>
        {
            capturedReq = req;
            capturedBody = await req.Content!.ReadAsStringAsync(ct);

            var jsonResp = JsonSerializer.Serialize(new
            {
                choices = new[]
                {
                    new
                    {
                        message = new
                        {
                            role = "assistant",
                            content = $"```bash\n{expectedCommands}\n```",
                        },
                    },
                },
            });

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(jsonResp, Encoding.UTF8, "application/json"),
            };
        });

        using var httpClient = new HttpClient(handler);
        using var service = new OcrService(httpClient);
        using var bmp = SyntheticImage.RenderSingleLine("chmod -u +x run.sh");

        var config = new AppConfig
        {
            ApiBaseUrl = "https://api.deepseek.com",
            ApiKey = "sk-deepseek-unit-test",
            Model = "deepseek-flash",
            EnableThinking = false,
        };

        var result = await service.RecognizeAsync(bmp, config);

        Assert.Equal(expectedCommands, result);
        Assert.NotNull(capturedReq);
        Assert.Equal("https://api.deepseek.com/chat/completions", capturedReq!.RequestUri!.ToString());
        Assert.Equal("Bearer", capturedReq.Headers.Authorization?.Scheme);
        Assert.Equal("sk-deepseek-unit-test", capturedReq.Headers.Authorization?.Parameter);

        Assert.NotNull(capturedBody);
        using var reqDoc = JsonDocument.Parse(capturedBody!);
        var root = reqDoc.RootElement;
        Assert.Equal("deepseek-flash", root.GetProperty("model").GetString());
        Assert.Equal("disabled", root.GetProperty("thinking").GetProperty("type").GetString());

        var userContent = root.GetProperty("messages")[1].GetProperty("content");
        var imgUrl = userContent[0].GetProperty("image_url").GetProperty("url").GetString();
        Assert.StartsWith("data:image/png;base64,", imgUrl, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RecognizeAsync_BlankSentinelResponse_ReturnsEmptyString()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
        {
            const string jsonResp = """{"choices":[{"message":{"content":"[EMPTY]"}}]}""";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(jsonResp, Encoding.UTF8, "application/json"),
            });
        });

        using var httpClient = new HttpClient(handler);
        using var service = new OcrService(httpClient);
        using var blank = new Bitmap(120, 50, PixelFormat.Format24bppRgb);

        var config = new AppConfig
        {
            ApiBaseUrl = "http://localhost:11434/v1",
            Model = "qwen2.5vl",
        };

        var actual = await service.RecognizeAsync(blank, config);
        Assert.Equal(string.Empty, actual);
    }

    [Fact]
    public async Task RecognizeAsync_StrictProxyRejectsOptionalFields_AutomaticallyRetriesMinimalPayload()
    {
        var callCount = 0;
        var handler = new StubHttpMessageHandler(async (req, ct) =>
        {
            callCount++;
            var body = await req.Content!.ReadAsStringAsync(ct);
            if (callCount == 1 && body.Contains("\"detail\"", StringComparison.Ordinal))
            {
                return new HttpResponseMessage(HttpStatusCode.BadRequest)
                {
                    Content = new StringContent("""{"error":{"message":"Extra inputs are not permitted: detail"}}""", Encoding.UTF8, "application/json"),
                };
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"choices":[{"message":{"content":"Fallback-OK"}}]}""", Encoding.UTF8, "application/json"),
            };
        });

        using var httpClient = new HttpClient(handler);
        using var service = new OcrService(httpClient);
        using var bmp = SyntheticImage.RenderSingleLine("Fallback-OK");

        var config = new AppConfig
        {
            ApiBaseUrl = "https://custom-vlm.example.com/v1",
            ApiKey = "sk-custom",
            Model = "custom-vl",
            ImageDetail = "high",
        };

        var text = await service.RecognizeAsync(bmp, config);
        Assert.Equal("Fallback-OK", text);
        Assert.Equal(2, callCount);
    }

    [Fact]
    public async Task RecognizeAsync_WrongDeepSeekTextModel_ThrowsHelpfulFlashHint()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest)
            {
                Content = new StringContent("""{"error":{"message":"This model does not support image input"}}""", Encoding.UTF8, "application/json"),
            }));

        using var httpClient = new HttpClient(handler);
        using var service = new OcrService(httpClient);
        using var bmp = SyntheticImage.RenderSingleLine("test");

        var config = new AppConfig
        {
            ApiBaseUrl = "https://api.deepseek.com",
            ApiKey = "sk-test",
            Model = "deepseek-v4-pro",
        };

        var ex = await Assert.ThrowsAsync<OcrException>(() => service.RecognizeAsync(bmp, config));
        Assert.Contains("deepseek-flash", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DefaultSystemPrompt_EnforcesStrictRegexAndSymbolFidelity()
    {
        Assert.Contains("STRICT SYMBOL & REGEX FIDELITY", OcrService.DefaultSystemPrompt, StringComparison.Ordinal);
        Assert.Contains("NEVER rewrite, merge, simplify", OcrService.DefaultSystemPrompt, StringComparison.Ordinal);
    }

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            responder(request, cancellationToken);
    }
}
