namespace SnapText;

/// <summary>
/// Lightweight one-step dialog accessible directly from the tray menu ("修改快捷键...")
/// so the user can press a new shortcut key combination and hit Enter/Save in 1 second.
/// </summary>
public sealed class HotkeyQuickDialog : Form
{
    private readonly HotkeyRecorderBox _recorder;
    private readonly Label _hintLabel;

    public HotkeyBinding SelectedBinding => _recorder.Binding;

    public HotkeyQuickDialog(HotkeyBinding currentBinding)
    {
        Text = Strings.HotkeyDialogTitle;
        Font = new Font("Microsoft YaHei UI", 9.25f, FontStyle.Regular, GraphicsUnit.Point);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = true;
        TopMost = true;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        var scale = DeviceDpi > 0 ? DeviceDpi / 96f : 1f;
        int S(int px) => (int)Math.Round(px * scale);

        var contentWidth = S(360);

        var root = new TableLayoutPanel
        {
            Location = Point.Empty,
            Padding = new Padding(S(20), S(16), S(20), S(16)),
            ColumnCount = 1,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var promptLabel = new Label
        {
            Text = Strings.HotkeyDialogPrompt,
            AutoSize = true,
            MaximumSize = new Size(contentWidth, 0),
            ForeColor = Color.FromArgb(30, 41, 59),
            Margin = new Padding(0, 0, 0, S(10)),
        };
        root.Controls.Add(promptLabel, 0, 0);

        _recorder = new HotkeyRecorderBox
        {
            Width = contentWidth,
            Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold, GraphicsUnit.Point),
            Binding = currentBinding,
            Margin = new Padding(0, 0, 0, S(8)),
        };

        _hintLabel = new Label
        {
            Text = Strings.HotkeyRecorderGuide,
            AutoSize = true,
            MaximumSize = new Size(contentWidth, 0),
            MinimumSize = new Size(0, S(20)),
            ForeColor = Color.FromArgb(100, 116, 139),
            Font = new Font(Font.FontFamily, 8.25f, FontStyle.Regular, GraphicsUnit.Point),
            Margin = new Padding(0, 0, 0, S(12)),
        };

        _recorder.BindingChanged += (_, binding) =>
        {
            _hintLabel.ForeColor = Color.FromArgb(21, 128, 61);
            _hintLabel.Text = Strings.HotkeyRecordedReady(binding.ToString());
        };
        _recorder.InvalidKeyAttempted += (_, msg) =>
        {
            _hintLabel.ForeColor = Color.FromArgb(185, 28, 28);
            _hintLabel.Text = msg;
        };

        root.Controls.Add(_recorder, 0, 1);
        root.Controls.Add(_hintLabel, 0, 2);

        var buttonBar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };
        buttonBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        buttonBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        buttonBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var resetButton = new Button
        {
            Text = Strings.BtnResetDefaultHotkey,
            AutoSize = true,
            MinimumSize = new Size(S(92), S(32)),
            Padding = new Padding(S(8), S(2), S(8), S(2)),
            Anchor = AnchorStyles.Left,
        };
        resetButton.Click += (_, _) =>
        {
            _recorder.Binding = HotkeyBinding.Default;
            _hintLabel.ForeColor = Color.FromArgb(21, 128, 61);
            _hintLabel.Text = Strings.HotkeyRecordedReady(HotkeyBinding.Default.ToString());
            _recorder.Focus();
        };

        var saveButton = new Button
        {
            Text = Strings.BtnSave,
            AutoSize = true,
            MinimumSize = new Size(S(84), S(32)),
            Padding = new Padding(S(8), S(2), S(8), S(2)),
            Margin = new Padding(0, 0, S(8), 0),
            DialogResult = DialogResult.OK,
        };

        var cancelButton = new Button
        {
            Text = Strings.BtnCancel,
            AutoSize = true,
            MinimumSize = new Size(S(84), S(32)),
            Padding = new Padding(S(8), S(2), S(8), S(2)),
            DialogResult = DialogResult.Cancel,
        };

        buttonBar.Controls.Add(resetButton, 0, 0);
        buttonBar.Controls.Add(saveButton, 1, 0);
        buttonBar.Controls.Add(cancelButton, 2, 0);
        root.Controls.Add(buttonBar, 0, 3);

        Controls.Add(root);
        AcceptButton = saveButton;
        CancelButton = cancelButton;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _recorder.Focus();
    }
}
