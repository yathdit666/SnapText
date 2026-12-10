using System.Runtime.InteropServices;

namespace SnapText;

public sealed class HotkeyWindow : NativeWindow, IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const int HotkeyId = 0x5354; // 'ST'
    private const uint MOD_NOREPEAT = 0x4000;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private bool _isRegistered;
    private bool _disposed;

    public HotkeyBinding? RegisteredBinding { get; private set; }

    public event EventHandler? HotkeyPressed;

    public HotkeyWindow()
    {
        CreateHandle(new CreateParams
        {
            Caption = "SnapTextHotkeySink",
        });
    }

    public bool Register(HotkeyBinding binding)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        Unregister();

        var modifiers = (uint)binding.Modifiers | MOD_NOREPEAT;
        var vk = (uint)binding.Key;

        if (RegisterHotKey(Handle, HotkeyId, modifiers, vk))
        {
            _isRegistered = true;
            RegisteredBinding = binding;
            return true;
        }

        RegisteredBinding = null;
        return false;
    }

    public void Unregister()
    {
        if (_isRegistered && Handle != IntPtr.Zero)
        {
            UnregisterHotKey(Handle, HotkeyId);
            _isRegistered = false;
            RegisteredBinding = null;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY && (int)m.WParam == HotkeyId)
        {
            HotkeyPressed?.Invoke(this, EventArgs.Empty);
            return;
        }

        base.WndProc(ref m);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Unregister();
        if (Handle != IntPtr.Zero)
        {
            DestroyHandle();
        }
    }
}
