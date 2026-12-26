using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace SnapText;

public enum ToastKind
{
    Info,
    Success,
    Warning,
    Error,
}

public sealed class ToastForm : Form
{
    private const int WS_EX_TOPMOST = 0x00000008;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_NOACTIVATE = 0x08000000;
    private const int SW_SHOWNOACTIVATE = 4;
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_SHOWWINDOW = 0x0040;
    private static readonly IntPtr HWND_TOPMOST = new(-1);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(
        IntPtr hWnd,
        IntPtr hWndInsertAfter,
        int X,
        int Y,
        int cx,
        int cy,
        uint uFlags);

    private static ToastForm? _activeToast;

    private readonly string _title;
    private readonly string _preview;
    private readonly ToastKind _kind;
    private readonly int _durationMs;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly DateTime _shownAtUtc;

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOPMOST | WS_EX_TOOLWINDOW;
            return cp;
        }
    }

    private ToastForm(string title, string body, ToastKind kind, int durationMs)
    {
        _title = title;
        _preview = FormatPreview(body);
        _kind = kind;
        _durationMs = Math.Clamp(durationMs, 500, 60_000);

        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        BackColor = Color.FromArgb(30, 41, 59);
        Opacity = 0.96;

        MeasureAndPosition();

        _shownAtUtc = DateTime.UtcNow;
        _timer = new System.Windows.Forms.Timer { Interval = 30 };
        _timer.Tick += OnTimerTick;
    }

    public static void DismissActive()
    {
        if (_activeToast is { IsDisposed: false } old)
        {
            _activeToast = null;
            try
            {
                old.Close();
                old.Dispose();
            }
            catch
            {
                // Ignore disposal race
            }
        }
    }

    public static void ShowToast(string title, string body, ToastKind kind = ToastKind.Success, int durationMs = 1500)
    {
        DismissActive();

        var toast = new ToastForm(title, body, kind, durationMs);
        _activeToast = toast;
        toast.ShowNonActivating();
    }

    private void ShowNonActivating()
    {
        if (!IsHandleCreated)
        {
            CreateHandle();
        }

        ShowWindow(Handle, SW_SHOWNOACTIVATE);
        SetWindowPos(Handle, HWND_TOPMOST, Left, Top, Width, Height, SWP_NOACTIVATE | SWP_SHOWWINDOW);
        _timer.Start();
    }

    private void MeasureAndPosition()
    {
        var screen = Screen.FromPoint(Cursor.Position);
        var workArea = screen.WorkingArea;
        var scale = DeviceDpi / 96f;

        var maxWidth = (int)Math.Round(360 * scale);
        var minWidth = (int)Math.Round(220 * scale);
        var padX = (int)Math.Round(16 * scale);
        var padY = (int)Math.Round(12 * scale);
        var gapY = (int)Math.Round(4 * scale);

        using var g = CreateGraphics();
        using var titleFont = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold, GraphicsUnit.Point);
        using var bodyFont = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular, GraphicsUnit.Point);

        var innerMaxWidth = maxWidth - padX * 2;
        var titleSize = TextRenderer.MeasureText(g, _title, titleFont, new Size(innerMaxWidth, 0), TextFormatFlags.NoPrefix);
        var bodySize = string.IsNullOrEmpty(_preview)
            ? Size.Empty
            : TextRenderer.MeasureText(
                g,
                _preview,
                bodyFont,
                new Size(innerMaxWidth, (int)Math.Round(56 * scale)),
                TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        var contentW = Math.Max(titleSize.Width, bodySize.Width);
        var width = Math.Clamp(contentW + padX * 2, minWidth, maxWidth);
        var height = padY * 2 + titleSize.Height + (bodySize.Height > 0 ? gapY + bodySize.Height : 0);

        var margin = (int)Math.Round(16 * scale);
        Bounds = new Rectangle(
            workArea.Right - width - margin,
            workArea.Bottom - height - margin,
            width,
            height);

        using var regionPath = OverlayForm.CreateRoundedRect(new Rectangle(0, 0, width, height), (int)Math.Round(10 * scale));
        Region = new Region(regionPath);
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        var elapsed = (DateTime.UtcNow - _shownAtUtc).TotalMilliseconds;
        if (elapsed >= _durationMs)
        {
            _timer.Stop();
            Close();
            return;
        }

        var fadeWindow = Math.Min(250.0, _durationMs * 0.35);
        var remaining = _durationMs - elapsed;
        if (remaining < fadeWindow)
        {
            Opacity = Math.Clamp(0.96 * (remaining / fadeWindow), 0.05, 0.96);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        _timer.Stop();
        Close();
        base.OnMouseDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var scale = DeviceDpi / 96f;
        var accentColor = _kind switch
        {
            ToastKind.Info => Color.FromArgb(129, 140, 248),
            ToastKind.Success => Color.FromArgb(56, 189, 248),
            ToastKind.Warning => Color.FromArgb(251, 191, 36),
            _ => Color.FromArgb(248, 113, 113),
        };

        var clientRect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var borderPath = OverlayForm.CreateRoundedRect(clientRect, (int)Math.Round(10 * scale));
        using var borderPen = new Pen(Color.FromArgb(160, accentColor), 1.5f);
        g.DrawPath(borderPen, borderPath);

        var padX = (int)Math.Round(16 * scale);
        var padY = (int)Math.Round(12 * scale);
        var gapY = (int)Math.Round(4 * scale);
        var innerW = Width - padX * 2;

        using var titleFont = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold, GraphicsUnit.Point);
        var titleSize = TextRenderer.MeasureText(g, _title, titleFont, new Size(innerW, 0), TextFormatFlags.NoPrefix);
        var titleRect = new Rectangle(padX, padY, innerW, titleSize.Height);
        TextRenderer.DrawText(g, _title, titleFont, titleRect, accentColor, TextFormatFlags.Left | TextFormatFlags.NoPrefix);

        if (!string.IsNullOrEmpty(_preview))
        {
            using var bodyFont = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
            var bodyTop = titleRect.Bottom + gapY;
            var bodyRect = new Rectangle(padX, bodyTop, innerW, Math.Max(0, Height - bodyTop - padY));
            TextRenderer.DrawText(
                g,
                _preview,
                bodyFont,
                bodyRect,
                Color.FromArgb(226, 232, 240),
                TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    private static string FormatPreview(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var lines = text
            .Replace("\r\n", "\n")
            .Replace('\r', '\n')
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var joined = lines.Length <= 2
            ? string.Join("\n", lines)
            : $"{lines[0]}\n{lines[1]} …";

        return joined.Length > 120 ? string.Concat(joined.AsSpan(0, 119), "…") : joined;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Stop();
            _timer.Dispose();
            if (ReferenceEquals(_activeToast, this))
            {
                _activeToast = null;
            }
        }

        base.Dispose(disposing);
    }
}
