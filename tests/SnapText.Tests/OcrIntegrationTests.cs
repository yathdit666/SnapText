using SkiaSharp;

namespace SnapText.Tests;

public sealed class OcrEngineFixture : IDisposable
{
    public string CacheDirectory { get; }
    public OcrService Service { get; }

    public OcrEngineFixture()
    {
        CacheDirectory = Path.Combine(AppContext.BaseDirectory, "test-models-cache");
        Service = new OcrService(CacheDirectory);
    }

    public void Dispose()
    {
        Service.Dispose();
    }
}

public sealed class OcrIntegrationTests : IClassFixture<OcrEngineFixture>
{
    private readonly OcrService _ocr;

    public OcrIntegrationTests(OcrEngineFixture fixture)
    {
        _ocr = fixture.Service;
    }

    [Fact]
    public async Task RecognizeAsync_SmallTightCropAlphanumericCodeWithConfusableGlyphs_ExactMatch()
    {
        // Specifically exercises 1 / I and 0 / O in a small 16px single-line UI crop (triggers automatic upscaling)
        const string expectedCode = "xK71I0Oq";
        using var bmp = SyntheticImage.RenderSingleLine(
            expectedCode,
            fontSize: 16f,
            preferredFontFamily: "Microsoft YaHei",
            padX: 6,
            padY: 4);

        Assert.True(bmp.Height < 64, "Test crop should be < 64px tall to exercise automatic upscaling.");
        var actual = await _ocr.RecognizeAsync(bmp);
        Assert.Equal(expectedCode, actual);
    }

    [Fact]
    public async Task RecognizeAsync_DarkModeUrlSnippet_ExactMatch()
    {
        const string expectedUrl = "https://github.com/yathdit/SnapText";
        using var bmp = SyntheticImage.RenderSingleLine(
            expectedUrl,
            fontSize: 17f,
            preferredFontFamily: "Consolas",
            background: new SKColor(15, 23, 42),
            foreground: new SKColor(241, 245, 249),
            padX: 10,
            padY: 6);

        var actual = await _ocr.RecognizeAsync(bmp);
        Assert.Equal(expectedUrl, actual);
    }

    [Fact]
    public async Task RecognizeAsync_SyntheticDialog_SubRegionsAndFullBodyMatchExactly()
    {
        const string expectedCode = "mR8pQ4vZn";
        const string expectedDateLine = "有效期：2026年11月16日-2026年12月13日";
        const string expectedUrl = "https://portal.example.edu.cn/redeem";

        var layout = SyntheticImage.RenderRedemptionDialog(expectedCode, expectedDateLine, expectedUrl);
        using var full = layout.FullImage;

        // 1. User snips ONLY the redemption code value
        using (var codeCrop = SyntheticImage.Crop(full, layout.CodeValueRegion))
        {
            var codeResult = await _ocr.RecognizeAsync(codeCrop);
            Assert.Equal(expectedCode, codeResult);
        }

        // 2. User snips ONLY the URL
        using (var urlCrop = SyntheticImage.Crop(full, layout.UrlValueRegion))
        {
            var urlResult = await _ocr.RecognizeAsync(urlCrop);
            Assert.Equal(expectedUrl, urlResult);
        }

        // 3. User snips the entire 3-line dialog body
        using (var bodyCrop = SyntheticImage.Crop(full, layout.BodyRegion))
        {
            var bodyResult = await _ocr.RecognizeAsync(bodyCrop);
            var expectedBody =
                $"兑换码：{expectedCode}\n" +
                $"{expectedDateLine}\n" +
                $"访问网址：{expectedUrl}";
            Assert.Equal(expectedBody, bodyResult);
        }
    }

    [Fact]
    public async Task RecognizeAsync_BlankImage_ReturnsEmptyString()
    {
        using var blank = new SKBitmap(180, 60, SKColorType.Bgra8888, SKAlphaType.Opaque);
        blank.Erase(SKColors.White);

        var actual = await _ocr.RecognizeAsync(blank);
        Assert.Equal(string.Empty, actual);
    }

    [Fact]
    public async Task RecognizeAsync_OptionalLocalRealScreenshot_IfPresent_RecognizesExpectedContent()
    {
        // local-assets/ is gitignored; this runs automatically when a local test screenshot is placed there
        var repoRoot = FindRepoRoot();
        if (repoRoot is null)
        {
            return;
        }

        var localAsset = Path.Combine(repoRoot, "local-assets", "csp_code.png");
        if (!File.Exists(localAsset))
        {
            return;
        }

        using var bmp = SKBitmap.Decode(localAsset);
        Assert.NotNull(bmp);

        var text = await _ocr.RecognizeAsync(bmp!);
        Assert.Contains("eWAq8tGm", text);
        Assert.Contains("有效期：2026年11月16日-2026年12月13日", text);
        Assert.Contains("https://sim.csp.thusaac.com", text);
    }

    private static string? FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "SnapText.sln")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        return null;
    }
}
