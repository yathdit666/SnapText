using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace SnapText;

internal static class TrayIconFactory
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    public static Icon CreateTrayIcon()
    {
        const int size = 32;
        using var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            var bgRect = new Rectangle(1, 1, size - 2, size - 2);
            using var bgPath = OverlayForm.CreateRoundedRect(bgRect, 7);
            using var bgBrush = new LinearGradientBrush(
                bgRect,
                Color.FromArgb(2, 132, 199),
                Color.FromArgb(15, 23, 42),
                LinearGradientMode.ForwardDiagonal);
            g.FillPath(bgBrush, bgPath);

            using var borderPen = new Pen(Color.FromArgb(200, 56, 189, 248), 1.5f);
            g.DrawPath(borderPen, bgPath);

            // Draw viewfinder corners
            using var cornerPen = new Pen(Color.FromArgb(245, 248, 250, 252), 2.2f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
            };

            const int m = 6;
            const int len = 5;
            // Top-left
            g.DrawLine(cornerPen, m, m + len, m, m);
            g.DrawLine(cornerPen, m, m, m + len, m);
            // Top-right
            g.DrawLine(cornerPen, size - m - len, m, size - m, m);
            g.DrawLine(cornerPen, size - m, m, size - m, m + len);
            // Bottom-left
            g.DrawLine(cornerPen, m, size - m - len, m, size - m);
            g.DrawLine(cornerPen, m, size - m, m + len, size - m);
            // Bottom-right
            g.DrawLine(cornerPen, size - m - len, size - m, size - m, size - m);
            g.DrawLine(cornerPen, size - m, size - m - len, size - m, size - m);

            // Draw crisp 'T' glyph in center
            using var textPen = new Pen(Color.White, 2.6f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
            };
            g.DrawLine(textPen, 11, 11, 21, 11);
            g.DrawLine(textPen, 16, 11, 16, 22);
        }

        var hIcon = bmp.GetHicon();
        try
        {
            using var temp = Icon.FromHandle(hIcon);
            return (Icon)temp.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }
}
