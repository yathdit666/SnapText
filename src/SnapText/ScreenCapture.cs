using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace SnapText;

public sealed class CapturedScreen : IDisposable
{
    public Bitmap Bitmap { get; }
    public Rectangle VirtualBounds { get; }

    public CapturedScreen(Bitmap bitmap, Rectangle virtualBounds)
    {
        Bitmap = bitmap;
        VirtualBounds = virtualBounds;
    }

    public Bitmap? CropSelection(Rectangle clientSelection, int minSize = 4)
    {
        var bounds = new Rectangle(0, 0, Bitmap.Width, Bitmap.Height);
        var clamped = Rectangle.Intersect(clientSelection, bounds);
        if (clamped.Width < minSize || clamped.Height < minSize)
        {
            return null;
        }

        return Bitmap.Clone(clamped, PixelFormat.Format32bppPArgb);
    }

    public void Dispose()
    {
        Bitmap.Dispose();
    }
}

public static class ScreenCapture
{
    private const int SM_XVIRTUALSCREEN = 76;
    private const int SM_YVIRTUALSCREEN = 77;
    private const int SM_CXVIRTUALSCREEN = 78;
    private const int SM_CYVIRTUALSCREEN = 79;

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    public static Rectangle GetPhysicalVirtualScreenBounds()
    {
        var left = GetSystemMetrics(SM_XVIRTUALSCREEN);
        var top = GetSystemMetrics(SM_YVIRTUALSCREEN);
        var width = GetSystemMetrics(SM_CXVIRTUALSCREEN);
        var height = GetSystemMetrics(SM_CYVIRTUALSCREEN);

        if (width <= 0 || height <= 0)
        {
            return SystemInformation.VirtualScreen;
        }

        return new Rectangle(left, top, width, height);
    }

    public static CapturedScreen CaptureVirtualScreen()
    {
        var bounds = GetPhysicalVirtualScreenBounds();
        var bitmap = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppPArgb);
        try
        {
            using var g = Graphics.FromImage(bitmap);
            g.CopyFromScreen(
                sourceX: bounds.Left,
                sourceY: bounds.Top,
                destinationX: 0,
                destinationY: 0,
                blockRegionSize: bounds.Size,
                copyPixelOperation: CopyPixelOperation.SourceCopy);

            return new CapturedScreen(bitmap, bounds);
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
    }
}
