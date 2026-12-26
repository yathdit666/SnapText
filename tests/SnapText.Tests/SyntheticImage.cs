using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace SnapText.Tests;

public static class SyntheticImage
{
    public static Bitmap RenderSingleLine(
        string text,
        float fontSize = 18f,
        string preferredFontFamily = "Consolas",
        Color? background = null,
        Color? foreground = null,
        int padX = 12,
        int padY = 8)
    {
        var bg = background ?? Color.White;
        var fg = foreground ?? Color.FromArgb(30, 41, 59);

        using var font = new Font(preferredFontFamily, fontSize, FontStyle.Regular, GraphicsUnit.Pixel);
        SizeF measured;
        using (var probeBmp = new Bitmap(1, 1))
        using (var probeG = Graphics.FromImage(probeBmp))
        {
            measured = probeG.MeasureString(text, font);
        }

        var width = Math.Max(32, (int)Math.Ceiling(measured.Width) + padX * 2);
        var height = Math.Max(20, (int)Math.Ceiling(measured.Height) + padY * 2);

        var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bitmap);
        g.Clear(bg);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        using var brush = new SolidBrush(fg);
        g.DrawString(text, font, brush, new PointF(padX, padY));
        return bitmap;
    }
}
