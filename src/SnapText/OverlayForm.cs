using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace SnapText;

public sealed class OverlayForm : Form
{
    private static readonly IntPtr HWND_TOPMOST = new(-1);
    private const uint SWP_SHOWWINDOW = 0x0040;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(
        IntPtr hWnd,
        IntPtr hWndInsertAfter,
        int X,
        int Y,
        int cx,
        int cy,
        uint uFlags);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    private readonly Bitmap _screenshot;
    private readonly Bitmap _dimmedScreenshot;
    private readonly Rectangle _virtualBounds;
    private readonly Rectangle _activeMonitorClientBounds;

    private bool _isDragging;
    private Point _dragStart;
    private Point _dragCurrent;

    public Rectangle SelectedRegion { get; private set; }

    public OverlayForm(CapturedScreen captured)
    {
        ArgumentNullException.ThrowIfNull(captured);

        _screenshot = captured.Bitmap;
        _virtualBounds = captured.VirtualBounds;
        _dimmedScreenshot = CreateDimmedBitmap(_screenshot);

        var activeScreen = Screen.FromPoint(Cursor.Position).Bounds;
        _activeMonitorClientBounds = new Rectangle(
            activeScreen.X - _virtualBounds.X,
            activeScreen.Y - _virtualBounds.Y,
            activeScreen.Width,
            activeScreen.Height);

        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        KeyPreview = true;
        Cursor = Cursors.Cross;
        BackColor = Color.Black;
        Bounds = _virtualBounds;

        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer,
            true);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        SetWindowPos(
            Handle,
            HWND_TOPMOST,
            _virtualBounds.X,
            _virtualBounds.Y,
            _virtualBounds.Width,
            _virtualBounds.Height,
            SWP_SHOWWINDOW);
        SetForegroundWindow(Handle);
        Activate();
        Focus();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            e.Handled = true;
            CancelAndClose();
            return;
        }

        base.OnKeyDown(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
        {
            CancelAndClose();
            return;
        }

        if (e.Button == MouseButtons.Left)
        {
            _isDragging = true;
            _dragStart = e.Location;
            _dragCurrent = e.Location;
            Capture = true;
            Invalidate();
        }

        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_isDragging)
        {
            _dragCurrent = e.Location;
            Invalidate();
        }

        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && _isDragging)
        {
            _isDragging = false;
            Capture = false;
            _dragCurrent = e.Location;

            var rect = NormalizeRect(_dragStart, _dragCurrent);
            rect = Rectangle.Intersect(rect, new Rectangle(0, 0, _screenshot.Width, _screenshot.Height));

            if (rect.Width < 4 || rect.Height < 4)
            {
                CancelAndClose();
                return;
            }

            SelectedRegion = rect;
            DialogResult = DialogResult.OK;
            Close();
            return;
        }

        base.OnMouseUp(e);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // Painted completely in OnPaint to eliminate flicker.
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.CompositingMode = CompositingMode.SourceCopy;
        g.DrawImageUnscaled(_dimmedScreenshot, 0, 0);
        g.CompositingMode = CompositingMode.SourceOver;

        if (_isDragging)
        {
            var sel = Rectangle.Intersect(
                NormalizeRect(_dragStart, _dragCurrent),
                new Rectangle(0, 0, _screenshot.Width, _screenshot.Height));

            if (sel.Width > 0 && sel.Height > 0)
            {
                g.DrawImage(_screenshot, sel, sel, GraphicsUnit.Pixel);

                using var outerPen = new Pen(Color.FromArgb(180, 15, 23, 42), 3f);
                using var accentPen = new Pen(Color.FromArgb(255, 56, 189, 248), 2f);
                g.DrawRectangle(outerPen, sel);
                g.DrawRectangle(accentPen, sel);

                DrawSizeBadge(g, sel);
            }
        }
        else
        {
            DrawHintBanner(g);
        }
    }

    private void DrawSizeBadge(Graphics g, Rectangle sel)
    {
        var label = $"{sel.Width} × {sel.Height}";
        var dpiScale = DeviceDpi / 96f;
        using var badgeFont = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
        var textSize = TextRenderer.MeasureText(g, label, badgeFont);
        var padX = (int)Math.Round(8 * dpiScale);
        var padY = (int)Math.Round(4 * dpiScale);
        var boxW = textSize.Width + padX * 2;
        var boxH = textSize.Height + padY * 2;

        var boxX = sel.Left;
        var boxY = sel.Top - boxH - (int)Math.Round(6 * dpiScale);
        if (boxY < 4)
        {
            boxY = sel.Bottom + (int)Math.Round(6 * dpiScale);
        }
        if (boxX + boxW > ClientSize.Width - 4)
        {
            boxX = Math.Max(4, ClientSize.Width - boxW - 4);
        }

        var badgeRect = new Rectangle(boxX, boxY, boxW, boxH);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = CreateRoundedRect(badgeRect, (int)Math.Round(6 * dpiScale));
        using var bgBrush = new SolidBrush(Color.FromArgb(220, 15, 23, 42));
        using var borderPen = new Pen(Color.FromArgb(140, 56, 189, 248), 1f);
        g.FillPath(bgBrush, path);
        g.DrawPath(borderPen, path);

        TextRenderer.DrawText(
            g,
            label,
            badgeFont,
            badgeRect,
            Color.FromArgb(241, 245, 249),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }

    private void DrawHintBanner(Graphics g)
    {
        var dpiScale = DeviceDpi / 96f;
        using var font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Regular, GraphicsUnit.Point);
        var hint = Strings.OverlayHint;
        var textSize = TextRenderer.MeasureText(g, hint, font);

        var padX = (int)Math.Round(18 * dpiScale);
        var padY = (int)Math.Round(10 * dpiScale);
        var boxW = textSize.Width + padX * 2;
        var boxH = textSize.Height + padY * 2;

        var boxX = _activeMonitorClientBounds.Left + (_activeMonitorClientBounds.Width - boxW) / 2;
        var boxY = _activeMonitorClientBounds.Top + (int)Math.Round(36 * dpiScale);

        var rect = new Rectangle(boxX, boxY, boxW, boxH);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = CreateRoundedRect(rect, (int)Math.Round(10 * dpiScale));
        using var bgBrush = new SolidBrush(Color.FromArgb(225, 15, 23, 42));
        using var borderPen = new Pen(Color.FromArgb(150, 56, 189, 248), 1.2f);
        g.FillPath(bgBrush, path);
        g.DrawPath(borderPen, path);

        TextRenderer.DrawText(
            g,
            hint,
            font,
            rect,
            Color.FromArgb(248, 250, 252),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }

    internal static Rectangle NormalizeRect(Point a, Point b)
    {
        var left = Math.Min(a.X, b.X);
        var top = Math.Min(a.Y, b.Y);
        var right = Math.Max(a.X, b.X);
        var bottom = Math.Max(a.Y, b.Y);
        return new Rectangle(left, top, right - left, bottom - top);
    }

    private static Bitmap CreateDimmedBitmap(Bitmap original)
    {
        var dimmed = new Bitmap(original.Width, original.Height, PixelFormat.Format32bppPArgb);
        using var g = Graphics.FromImage(dimmed);
        g.DrawImageUnscaled(original, 0, 0);
        using var veil = new SolidBrush(Color.FromArgb(115, 0, 0, 0));
        g.FillRectangle(veil, 0, 0, original.Width, original.Height);
        return dimmed;
    }

    internal static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        var diameter = Math.Max(2, radius * 2);
        var arc = new Rectangle(bounds.Location, new Size(diameter, diameter));

        path.AddArc(arc, 180, 90);
        arc.X = bounds.Right - diameter;
        path.AddArc(arc, 270, 90);
        arc.Y = bounds.Bottom - diameter;
        path.AddArc(arc, 0, 90);
        arc.X = bounds.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }

    private void CancelAndClose()
    {
        _isDragging = false;
        Capture = false;
        DialogResult = DialogResult.Cancel;
        Close();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _dimmedScreenshot.Dispose();
        }

        base.Dispose(disposing);
    }
}
