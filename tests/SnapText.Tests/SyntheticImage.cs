using SkiaSharp;

namespace SnapText.Tests;

public sealed record SyntheticDialogLayout(
    SKBitmap FullImage,
    SKRectI CodeValueRegion,
    SKRectI UrlValueRegion,
    SKRectI BodyRegion);

public static class SyntheticImage
{
    public static SKBitmap RenderSingleLine(
        string text,
        float fontSize = 18f,
        string preferredFontFamily = "Consolas",
        SKColor? background = null,
        SKColor? foreground = null,
        int padX = 12,
        int padY = 8)
    {
        var bg = background ?? SKColors.White;
        var fg = foreground ?? new SKColor(30, 41, 59);

        using var typeface = ResolveTypeface(preferredFontFamily, text);
        using var font = new SKFont(typeface, fontSize)
        {
            Edging = SKFontEdging.SubpixelAntialias,
            Subpixel = true,
        };
        using var paint = new SKPaint
        {
            Color = fg,
            IsAntialias = true,
        };

        var textWidth = (int)Math.Ceiling(font.MeasureText(text, out var bounds));
        var metrics = font.Metrics;
        var textHeight = (int)Math.Ceiling(metrics.Descent - metrics.Ascent);

        var width = Math.Max(32, textWidth + padX * 2);
        var height = Math.Max(20, textHeight + padY * 2);

        var bitmap = new SKBitmap(width, height, SKColorType.Bgra8888, SKAlphaType.Opaque);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(bg);

        var baselineY = padY - metrics.Ascent;
        canvas.DrawText(text, padX - Math.Min(0f, bounds.Left), baselineY, SKTextAlign.Left, font, paint);
        return bitmap;
    }

    public static SyntheticDialogLayout RenderRedemptionDialog(
        string code,
        string dateRangeLine,
        string url)
    {
        const int width = 560;
        const int height = 250;

        var bitmap = new SKBitmap(width, height, SKColorType.Bgra8888, SKAlphaType.Opaque);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(new SKColor(226, 232, 240));

        // Dialog card
        using (var cardPaint = new SKPaint { Color = SKColors.White, IsAntialias = true })
        {
            canvas.DrawRect(new SKRect(20, 20, width - 20, height - 20), cardPaint);
        }

        // Header bar
        using (var headerPaint = new SKPaint { Color = new SKColor(49, 108, 168), IsAntialias = true })
        {
            canvas.DrawRect(new SKRect(20, 20, width - 20, 64), headerPaint);
        }

        using var cjkTypeface = ResolveTypeface("Microsoft YaHei", "兑换码有效期网址");
        using var codeTypeface = ResolveTypeface("Consolas", code);

        using var headerFont = new SKFont(cjkTypeface, 16f) { Edging = SKFontEdging.Antialias };
        using var bodyFont = new SKFont(cjkTypeface, 16f) { Edging = SKFontEdging.Antialias };
        using var codeFont = new SKFont(codeTypeface, 17f) { Edging = SKFontEdging.Antialias };

        using var whitePaint = new SKPaint { Color = SKColors.White, IsAntialias = true };
        using var darkPaint = new SKPaint { Color = new SKColor(34, 34, 34), IsAntialias = true };
        using var linkPaint = new SKPaint { Color = new SKColor(37, 99, 235), IsAntialias = true };

        canvas.DrawText("系统兑换码通知", 40, 48, SKTextAlign.Left, headerFont, whitePaint);

        const float leftX = 44f;

        // Line 1: 兑换码：<code>
        const float line1Baseline = 104f;
        const string codeLabel = "兑换码：";
        var codeLabelW = bodyFont.MeasureText(codeLabel);
        canvas.DrawText(codeLabel, leftX, line1Baseline, SKTextAlign.Left, bodyFont, darkPaint);

        var codeX = leftX + codeLabelW + 2f;
        var codeW = codeFont.MeasureText(code);
        canvas.DrawText(code, codeX, line1Baseline, SKTextAlign.Left, codeFont, darkPaint);

        var codeMetrics = codeFont.Metrics;
        var codeRect = new SKRectI(
            (int)Math.Floor(codeX - 4),
            (int)Math.Floor(line1Baseline + codeMetrics.Ascent - 4),
            (int)Math.Ceiling(codeX + codeW + 6),
            (int)Math.Ceiling(line1Baseline + codeMetrics.Descent + 4));

        // Line 2: 有效期：...
        const float line2Baseline = 142f;
        canvas.DrawText(dateRangeLine, leftX, line2Baseline, SKTextAlign.Left, bodyFont, darkPaint);

        // Line 3: 访问网址：<url>
        const float line3Baseline = 180f;
        const string urlLabel = "访问网址：";
        var urlLabelW = bodyFont.MeasureText(urlLabel);
        canvas.DrawText(urlLabel, leftX, line3Baseline, SKTextAlign.Left, bodyFont, darkPaint);

        var urlX = leftX + urlLabelW + 2f;
        var urlW = bodyFont.MeasureText(url);
        canvas.DrawText(url, urlX, line3Baseline, SKTextAlign.Left, bodyFont, linkPaint);

        var bodyMetrics = bodyFont.Metrics;
        var urlRect = new SKRectI(
            (int)Math.Floor(urlX - 4),
            (int)Math.Floor(line3Baseline + bodyMetrics.Ascent - 4),
            (int)Math.Ceiling(urlX + urlW + 6),
            (int)Math.Ceiling(line3Baseline + bodyMetrics.Descent + 4));

        var bodyRect = new SKRectI(36, 76, width - 36, 202);
        return new SyntheticDialogLayout(bitmap, codeRect, urlRect, bodyRect);
    }

    public static SKBitmap Crop(SKBitmap source, SKRectI region)
    {
        var clamped = SKRectI.Intersect(region, new SKRectI(0, 0, source.Width, source.Height));
        var subset = new SKBitmap(clamped.Width, clamped.Height, source.ColorType, source.AlphaType);
        if (!source.ExtractSubset(subset, clamped))
        {
            using var canvas = new SKCanvas(subset);
            canvas.DrawBitmap(source, clamped, new SKRect(0, 0, clamped.Width, clamped.Height));
        }

        return subset;
    }

    private static SKTypeface ResolveTypeface(string preferredFamily, string sampleText)
    {
        var tf = SKTypeface.FromFamilyName(preferredFamily);
        if (tf is not null && tf.FamilyName.Equals(preferredFamily, StringComparison.OrdinalIgnoreCase))
        {
            return tf;
        }

        tf?.Dispose();

        foreach (var ch in sampleText)
        {
            if (ch > 127)
            {
                var matched = SKFontManager.Default.MatchCharacter(ch);
                if (matched is not null)
                {
                    return matched;
                }
            }
        }

        return SKTypeface.Default;
    }
}
