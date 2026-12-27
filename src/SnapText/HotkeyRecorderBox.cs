using System.ComponentModel;
using System.Runtime.InteropServices;

namespace SnapText;

/// <summary>
/// Interactive shortcut recorder control: user simply clicks the box and presses
/// the desired key combination (e.g. Ctrl+Shift+S, Alt+Q, F9, PrintScreen) directly on the keyboard.
/// </summary>
public sealed class HotkeyRecorderBox : TextBox
{
    private const int VK_LWIN = 0x5B;
    private const int VK_RWIN = 0x5C;

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    private HotkeyBinding _binding = HotkeyBinding.Default;
    private bool _isCapturingModifiers;

    public event EventHandler<HotkeyBinding>? BindingChanged;
    public event EventHandler<string>? InvalidKeyAttempted;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public HotkeyBinding Binding
    {
        get => _binding;
        set
        {
            _binding = value;
            _isCapturingModifiers = false;
            UpdateDisplayText();
        }
    }

    public HotkeyRecorderBox()
    {
        ReadOnly = true;
        ShortcutsEnabled = false;
        TabStop = true;
        Cursor = Cursors.Hand;
        TextAlign = HorizontalAlignment.Center;
        BackColor = Color.FromArgb(248, 250, 252);
        ForeColor = Color.FromArgb(15, 23, 42);
        UpdateDisplayText();
    }

    protected override void OnEnter(EventArgs e)
    {
        base.OnEnter(e);
        _isCapturingModifiers = false;
        BackColor = Color.FromArgb(239, 246, 255);
        ForeColor = Color.FromArgb(29, 78, 216);
        UpdateDisplayText();
        SelectionLength = 0;
    }

    protected override void OnLeave(EventArgs e)
    {
        base.OnLeave(e);
        _isCapturingModifiers = false;
        BackColor = Color.FromArgb(248, 250, 252);
        ForeColor = Color.FromArgb(15, 23, 42);
        UpdateDisplayText();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        SelectionLength = 0;
    }

    protected override bool IsInputKey(Keys keyData)
    {
        var keyCode = keyData & Keys.KeyCode;
        // Let Escape and Enter/Return bubble to dialog CancelButton / AcceptButton when no modifier is held
        if ((keyData & Keys.Modifiers) == Keys.None && keyCode is Keys.Escape or Keys.Return)
        {
            return false;
        }

        return true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        var mods = GetCurrentModifiers(e);
        var key = NormalizeMainKey(e.KeyCode);

        // Let bare Enter or Escape trigger dialog Save / Cancel smoothly
        if (mods == HotkeyModifiers.None && key is Keys.Return or Keys.Escape)
        {
            base.OnKeyDown(e);
            return;
        }

        e.Handled = true;
        e.SuppressKeyPress = true;

        if (key == Keys.None)
        {
            // Only modifier keys are pressed right now -> live preview "Ctrl+Alt+..."
            _isCapturingModifiers = true;
            Text = FormatModifierPreview(mods);
            SelectionLength = 0;
            return;
        }

        TryCommitKey(mods, key);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        var mods = GetCurrentModifiers(e);
        var key = NormalizeMainKey(e.KeyCode);

        // Windows often delivers PrintScreen only on WM_KEYUP
        if (key == Keys.PrintScreen)
        {
            e.Handled = true;
            TryCommitKey(mods, Keys.PrintScreen);
            return;
        }

        if (_isCapturingModifiers)
        {
            if (mods == HotkeyModifiers.None)
            {
                _isCapturingModifiers = false;
                UpdateDisplayText();
            }
            else
            {
                Text = FormatModifierPreview(mods);
                SelectionLength = 0;
            }
        }

        base.OnKeyUp(e);
    }

    private void TryCommitKey(HotkeyModifiers mods, Keys key)
    {
        var isStandaloneAllowed = (key >= Keys.F1 && key <= Keys.F24) || key == Keys.PrintScreen;
        if (mods == HotkeyModifiers.None && !isStandaloneAllowed)
        {
            _isCapturingModifiers = false;
            UpdateDisplayText();
            InvalidKeyAttempted?.Invoke(this, Strings.HotkeyNeedModifierHint);
            return;
        }

        var candidate = new HotkeyBinding(mods, key);
        // Ensure candidate round-trips through HotkeyBinding.TryParse cleanly
        if (!HotkeyBinding.TryParse(candidate.ToString(), out var canonical))
        {
            _isCapturingModifiers = false;
            UpdateDisplayText();
            InvalidKeyAttempted?.Invoke(this, Strings.HotkeyUnsupportedKeyHint);
            return;
        }

        _isCapturingModifiers = false;
        _binding = canonical;
        UpdateDisplayText();
        BindingChanged?.Invoke(this, _binding);
    }

    private void UpdateDisplayText()
    {
        Text = Focused
            ? Strings.HotkeyRecorderFocusedText(_binding.ToString())
            : _binding.ToString();
        SelectionStart = 0;
        SelectionLength = 0;
    }

    private static HotkeyModifiers GetCurrentModifiers(KeyEventArgs e)
    {
        var mods = HotkeyModifiers.None;
        if (e.Control) mods |= HotkeyModifiers.Control;
        if (e.Alt) mods |= HotkeyModifiers.Alt;
        if (e.Shift) mods |= HotkeyModifiers.Shift;
        if (IsWinKeyPressed() || e.KeyCode is Keys.LWin or Keys.RWin)
        {
            mods |= HotkeyModifiers.Win;
        }

        return mods;
    }

    private static bool IsWinKeyPressed() =>
        (GetAsyncKeyState(VK_LWIN) & 0x8000) != 0 ||
        (GetAsyncKeyState(VK_RWIN) & 0x8000) != 0;

    private static Keys NormalizeMainKey(Keys keyCode)
    {
        return keyCode switch
        {
            Keys.ControlKey or Keys.LControlKey or Keys.RControlKey or Keys.Control => Keys.None,
            Keys.ShiftKey or Keys.LShiftKey or Keys.RShiftKey or Keys.Shift => Keys.None,
            Keys.Menu or Keys.LMenu or Keys.RMenu or Keys.Alt => Keys.None,
            Keys.LWin or Keys.RWin => Keys.None,
            Keys.IMEConvert or Keys.IMENonconvert or Keys.IMEAccept or Keys.IMEModeChange or Keys.ProcessKey => Keys.None,
            _ => keyCode,
        };
    }

    private static string FormatModifierPreview(HotkeyModifiers mods)
    {
        var parts = new List<string>(5);
        if (mods.HasFlag(HotkeyModifiers.Control)) parts.Add("Ctrl");
        if (mods.HasFlag(HotkeyModifiers.Alt)) parts.Add("Alt");
        if (mods.HasFlag(HotkeyModifiers.Shift)) parts.Add("Shift");
        if (mods.HasFlag(HotkeyModifiers.Win)) parts.Add("Win");
        parts.Add("...");
        return string.Join("+", parts);
    }
}
