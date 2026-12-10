using System.Drawing.Imaging;
using RapidOcrNet;
using SkiaSharp;

namespace SnapText;

public sealed class OcrService : IDisposable
{
    private const int PadPixels = 16;
    private const int UpscaleHeightThreshold = 64;

    private readonly string? _customModelDirectory;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly RapidOcrOptions _options;
    private RapidOcr? _engine;
    private bool _disposed;

    public OcrService(string? customModelDirectory = null)
    {
        _customModelDirectory = customModelDirectory;
        _options = RapidOcrOptions.Default with
        {
            DoAngle = true,
            Padding = 32,
        };
    }

    public async Task WarmUpAsync(CancellationToken cancellationToken = default)
    {
        await Task.Run(async () =>
        {
            await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                EnsureInitialized();
                using var dummy = new SKBitmap(64, 32, SKColorType.Bgra8888, SKAlphaType.Premul);
                dummy.Erase(SKColors.White);
                _engine!.Detect(dummy, _options);
            }
            finally
            {
                _gate.Release();
            }
        }, cancellationToken).ConfigureAwait(false);
    }

    public async Task<string> RecognizeAsync(Bitmap cropBitmap, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cropBitmap);
        using var skBitmap = ToSkBitmap(cropBitmap);
        return await RecognizeAsync(skBitmap, cancellationToken).ConfigureAwait(false);
    }

    public async Task<string> RecognizeAsync(SKBitmap cropBitmap, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cropBitmap);

        return await Task.Run(async () =>
        {
            await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                EnsureInitialized();
                using var prepared = PrepareImage(cropBitmap);
                var result = _engine!.Detect(prepared, _options);
                return TextPostProcessor.Process(result);
            }
            finally
            {
                _gate.Release();
            }
        }, cancellationToken).ConfigureAwait(false);
    }

    public static SKBitmap ToSkBitmap(Bitmap bitmap)
    {
        ArgumentNullException.ThrowIfNull(bitmap);

        var rect = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
        var skBitmap = new SKBitmap(bitmap.Width, bitmap.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        var bmpData = bitmap.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
        try
        {
            var destPtr = skBitmap.GetPixels();
            var destStride = skBitmap.RowBytes;
            var rowBytes = bitmap.Width * 4;
            unsafe
            {
                var srcBase = (byte*)bmpData.Scan0;
                var dstBase = (byte*)destPtr;
                for (var y = 0; y < bitmap.Height; y++)
                {
                    Buffer.MemoryCopy(
                        srcBase + (long)y * bmpData.Stride,
                        dstBase + (long)y * destStride,
                        destStride,
                        rowBytes);
                }
            }
        }
        finally
        {
            bitmap.UnlockBits(bmpData);
        }

        return skBitmap;
    }

    internal static SKBitmap PrepareImage(SKBitmap source)
    {
        var scale = source.Height < 32 ? 3 : (source.Height < UpscaleHeightThreshold ? 2 : 1);
        var scaledWidth = Math.Max(1, source.Width * scale);
        var scaledHeight = Math.Max(1, source.Height * scale);

        var padColor = EstimateEdgeBackgroundColor(source);
        var finalWidth = scaledWidth + PadPixels * 2;
        var finalHeight = scaledHeight + PadPixels * 2;

        var output = new SKBitmap(finalWidth, finalHeight, SKColorType.Bgra8888, SKAlphaType.Opaque);
        using var canvas = new SKCanvas(output);
        canvas.Clear(padColor);

        if (scale == 1)
        {
            canvas.DrawBitmap(source, PadPixels, PadPixels);
        }
        else
        {
            using var scaled = source.Resize(
                new SKImageInfo(scaledWidth, scaledHeight, SKColorType.Bgra8888, SKAlphaType.Premul),
                new SKSamplingOptions(SKCubicResampler.Mitchell));
            if (scaled is not null)
            {
                canvas.DrawBitmap(scaled, PadPixels, PadPixels);
            }
            else
            {
                canvas.DrawBitmap(source, new SKRect(PadPixels, PadPixels, PadPixels + scaledWidth, PadPixels + scaledHeight));
            }
        }

        return output;
    }

    private static SKColor EstimateEdgeBackgroundColor(SKBitmap bmp)
    {
        if (bmp.Width <= 0 || bmp.Height <= 0)
        {
            return SKColors.White;
        }

        var rs = new List<byte>(bmp.Width * 2 + bmp.Height * 2);
        var gs = new List<byte>(rs.Capacity);
        var bs = new List<byte>(rs.Capacity);

        var stepX = Math.Max(1, bmp.Width / 32);
        var stepY = Math.Max(1, bmp.Height / 32);

        for (var x = 0; x < bmp.Width; x += stepX)
        {
            AddSample(bmp.GetPixel(x, 0), rs, gs, bs);
            if (bmp.Height > 1)
            {
                AddSample(bmp.GetPixel(x, bmp.Height - 1), rs, gs, bs);
            }
        }

        for (var y = 1; y < bmp.Height - 1; y += stepY)
        {
            AddSample(bmp.GetPixel(0, y), rs, gs, bs);
            if (bmp.Width > 1)
            {
                AddSample(bmp.GetPixel(bmp.Width - 1, y), rs, gs, bs);
            }
        }

        if (rs.Count == 0)
        {
            return SKColors.White;
        }

        rs.Sort();
        gs.Sort();
        bs.Sort();
        var mid = rs.Count / 2;
        return new SKColor(rs[mid], gs[mid], bs[mid]);
    }

    private static void AddSample(SKColor c, List<byte> rs, List<byte> gs, List<byte> bs)
    {
        if (c.Alpha < 128)
        {
            rs.Add(255);
            gs.Add(255);
            bs.Add(255);
        }
        else
        {
            rs.Add(c.Red);
            gs.Add(c.Green);
            bs.Add(c.Blue);
        }
    }

    private void EnsureInitialized()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_engine is not null)
        {
            return;
        }

        var paths = ModelStore.EnsureModelsExtracted(_customModelDirectory);
        var engine = new RapidOcr();
        try
        {
            engine.InitModels(
                detPath: paths.DetPath,
                clsPath: paths.ClsPath,
                recPath: paths.RecPath,
                keysPath: paths.KeysPath);
            _engine = engine;
        }
        catch
        {
            engine.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _engine?.Dispose();
        _engine = null;
        _gate.Dispose();
    }
}
