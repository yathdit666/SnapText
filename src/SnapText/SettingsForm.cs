using System.Diagnostics;
using System.Drawing.Imaging;

namespace SnapText;

public sealed class SettingsForm : Form
{
    private readonly OcrService _ocrService;
    private readonly string _configPath;
    private readonly ComboBox _presetCombo;
    private readonly TextBox _baseUrlBox;
    private readonly TextBox _apiKeyBox;
    private readonly CheckBox _showKeyCheck;
    private readonly TextBox _modelBox;
    private readonly Label _hintLabel;
    private readonly HotkeyRecorderBox _hotkeyRecorder;
    private readonly Label _hotkeyHintLabel;
    private readonly CheckBox _thinkingCheck;
    private readonly CheckBox _showToastCheck;
    private readonly Label _statusLabel;
    private readonly Button _testButton;
    private readonly Button _saveButton;
    private bool _suppressPresetEvent;
    private CancellationTokenSource? _testCts;

    public AppConfig UpdatedConfig { get; private set; }

    public SettingsForm(AppConfig currentConfig, string configPath, OcrService ocrService, bool isFirstRunPrompt = false)
    {
        ArgumentNullException.ThrowIfNull(currentConfig);
        ArgumentNullException.ThrowIfNull(ocrService);

        UpdatedConfig = currentConfig.Clone();
        _configPath = configPath;
        _ocrService = ocrService;

        Text = Strings.SettingsTitle;
        Font = new Font("Microsoft YaHei UI", 9.25f, FontStyle.Regular, GraphicsUnit.Point);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = true;
        TopMost = isFirstRunPrompt;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        var scale = DeviceDpi > 0 ? DeviceDpi / 96f : 1f;
        int S(int px) => (int)Math.Round(px * scale);

        var inputWidth = S(370);
        var fullRowMaxWidth = S(510);

        var root = new TableLayoutPanel
        {
            Location = Point.Empty,
            Padding = new Padding(S(18), S(14), S(18), S(16)),
            ColumnCount = 2,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var row = 0;

        if (isFirstRunPrompt)
        {
            var banner = new Label
            {
                Text = Strings.SettingsFirstRunBanner,
                AutoSize = true,
                MaximumSize = new Size(fullRowMaxWidth, 0),
                ForeColor = Color.FromArgb(30, 64, 175),
                BackColor = Color.FromArgb(239, 246, 255),
                Padding = new Padding(S(10), S(8), S(10), S(8)),
                Margin = new Padding(0, 0, 0, S(12)),
            };
            root.Controls.Add(banner, 0, row);
            root.SetColumnSpan(banner, 2);
            row++;
        }

        // 1. Provider Preset
        root.Controls.Add(CreateRowLabel(Strings.LabelPreset, S), 0, row);
        _presetCombo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = inputWidth,
            Margin = new Padding(0, S(3), 0, S(8)),
        };
        foreach (var preset in VlmPresets.All)
        {
            _presetCombo.Items.Add(preset.DisplayName);
        }
        _presetCombo.SelectedIndexChanged += OnPresetChanged;
        root.Controls.Add(_presetCombo, 1, row++);

        // 2. API Base URL
        root.Controls.Add(CreateRowLabel(Strings.LabelApiBaseUrl, S), 0, row);
        _baseUrlBox = new TextBox
        {
            Width = inputWidth,
            Margin = new Padding(0, S(3), 0, S(8)),
            Text = UpdatedConfig.GetEffectiveApiBaseUrl(),
        };
        _baseUrlBox.TextChanged += (_, _) => UpdateApiKeyPlaceholder();
        root.Controls.Add(_baseUrlBox, 1, row++);

        // 3. API Key + Show checkbox
        root.Controls.Add(CreateRowLabel(Strings.LabelApiKey, S), 0, row);
        var keyPanel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, 0, 0, S(6)),
        };

        _showKeyCheck = new CheckBox
        {
            Text = Strings.LabelShowKey,
            AutoSize = true,
            Margin = new Padding(S(8), S(5), 0, S(3)),
        };
        _showKeyCheck.CheckedChanged += (_, _) => _apiKeyBox!.UseSystemPasswordChar = !_showKeyCheck.Checked;

        _apiKeyBox = new TextBox
        {
            Width = Math.Max(S(220), inputWidth - _showKeyCheck.PreferredSize.Width - S(10)),
            UseSystemPasswordChar = true,
            Text = UpdatedConfig.ApiKey,
            Margin = new Padding(0, S(3), 0, S(3)),
        };

        keyPanel.Controls.Add(_apiKeyBox);
        keyPanel.Controls.Add(_showKeyCheck);
        root.Controls.Add(keyPanel, 1, row++);

        // 4. Model Name
        root.Controls.Add(CreateRowLabel(Strings.LabelModel, S), 0, row);
        _modelBox = new TextBox
        {
            Width = inputWidth,
            Margin = new Padding(0, S(3), 0, S(4)),
            Text = UpdatedConfig.GetEffectiveModel(),
        };
        root.Controls.Add(_modelBox, 1, row++);

        // 5. Preset Hint
        _hintLabel = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(inputWidth, 0),
            ForeColor = Color.FromArgb(100, 116, 139),
            Font = new Font(Font.FontFamily, 8.25f, FontStyle.Regular, GraphicsUnit.Point),
            Margin = new Padding(0, 0, 0, S(8)),
        };
        root.Controls.Add(new Label { AutoSize = true, Width = 0, Height = 0 }, 0, row);
        root.Controls.Add(_hintLabel, 1, row++);

        // 6. Interactive Hotkey Recorder + Reset Default button
        root.Controls.Add(CreateRowLabel(Strings.LabelHotkey, S), 0, row);
        var hotkeyPanel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, 0, 0, S(2)),
        };

        var resetHotkeyBtn = new Button
        {
            Text = Strings.BtnResetDefaultHotkey,
            AutoSize = true,
            MinimumSize = new Size(S(80), S(28)),
            Margin = new Padding(S(8), S(2), 0, S(2)),
        };

        _hotkeyRecorder = new HotkeyRecorderBox
        {
            Width = Math.Max(S(210), inputWidth - resetHotkeyBtn.PreferredSize.Width - S(10)),
            Binding = UpdatedConfig.GetEffectiveHotkey(out _),
            Margin = new Padding(0, S(3), 0, S(2)),
        };

        _hotkeyHintLabel = new Label
        {
            Text = Strings.HotkeyRecorderInlineHint,
            AutoSize = true,
            MaximumSize = new Size(inputWidth, 0),
            ForeColor = Color.FromArgb(100, 116, 139),
            Font = new Font(Font.FontFamily, 8.25f, FontStyle.Regular, GraphicsUnit.Point),
            Margin = new Padding(0, 0, 0, S(8)),
        };

        _hotkeyRecorder.BindingChanged += (_, binding) =>
        {
            _hotkeyHintLabel.ForeColor = Color.FromArgb(21, 128, 61);
            _hotkeyHintLabel.Text = Strings.HotkeyRecordedReady(binding.ToString());
        };
        _hotkeyRecorder.InvalidKeyAttempted += (_, msg) =>
        {
            _hotkeyHintLabel.ForeColor = Color.FromArgb(185, 28, 28);
            _hotkeyHintLabel.Text = msg;
        };
        resetHotkeyBtn.Click += (_, _) =>
        {
            _hotkeyRecorder.Binding = HotkeyBinding.Default;
            _hotkeyHintLabel.ForeColor = Color.FromArgb(21, 128, 61);
            _hotkeyHintLabel.Text = Strings.HotkeyRecordedReady(HotkeyBinding.Default.ToString());
        };

        hotkeyPanel.Controls.Add(_hotkeyRecorder);
        hotkeyPanel.Controls.Add(resetHotkeyBtn);
        root.Controls.Add(hotkeyPanel, 1, row++);

        root.Controls.Add(new Label { AutoSize = true, Width = 0, Height = 0 }, 0, row);
        root.Controls.Add(_hotkeyHintLabel, 1, row++);

        // 7. Checkboxes (Thinking + ShowToast)
        var optionsPanel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, S(2), 0, S(6)),
        };
        _thinkingCheck = new CheckBox
        {
            Text = Strings.LabelEnableThinking,
            Checked = UpdatedConfig.EnableThinking,
            AutoSize = true,
            MaximumSize = new Size(fullRowMaxWidth, 0),
            Margin = new Padding(0, S(2), 0, S(6)),
        };
        _showToastCheck = new CheckBox
        {
            Text = Strings.LabelShowToast,
            Checked = UpdatedConfig.ShowToast,
            AutoSize = true,
            MaximumSize = new Size(fullRowMaxWidth, 0),
            Margin = new Padding(0, S(2), 0, S(2)),
        };
        optionsPanel.Controls.Add(_thinkingCheck);
        optionsPanel.Controls.Add(_showToastCheck);
        root.Controls.Add(optionsPanel, 0, row);
        root.SetColumnSpan(optionsPanel, 2);
        row++;

        // 8. Test Status Label
        _statusLabel = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(fullRowMaxWidth, 0),
            MinimumSize = new Size(0, S(20)),
            ForeColor = Color.FromArgb(71, 85, 105),
            Margin = new Padding(0, S(2), 0, S(10)),
            Text = string.Empty,
        };
        root.Controls.Add(_statusLabel, 0, row);
        root.SetColumnSpan(_statusLabel, 2);
        row++;

        // 9. Bottom Buttons (Test API on left, Save & Cancel on right)
        var buttonBar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, S(4), 0, 0),
        };
        buttonBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        buttonBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        buttonBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _testButton = new Button
        {
            Text = Strings.BtnTestConnection,
            AutoSize = true,
            MinimumSize = new Size(S(96), S(32)),
            Padding = new Padding(S(8), S(2), S(8), S(2)),
            Anchor = AnchorStyles.Left,
        };
        _testButton.Click += OnTestConnectionAsync;

        _saveButton = new Button
        {
            Text = Strings.BtnSave,
            AutoSize = true,
            MinimumSize = new Size(S(88), S(32)),
            Padding = new Padding(S(8), S(2), S(8), S(2)),
            Margin = new Padding(0, 0, S(8), 0),
        };
        _saveButton.Click += OnSaveClicked;

        var cancelButton = new Button
        {
            Text = Strings.BtnCancel,
            AutoSize = true,
            MinimumSize = new Size(S(88), S(32)),
            Padding = new Padding(S(8), S(2), S(8), S(2)),
            DialogResult = DialogResult.Cancel,
        };

        buttonBar.Controls.Add(_testButton, 0, 0);
        buttonBar.Controls.Add(_saveButton, 1, 0);
        buttonBar.Controls.Add(cancelButton, 2, 0);

        root.Controls.Add(buttonBar, 0, row);
        root.SetColumnSpan(buttonBar, 2);

        Controls.Add(root);
        AcceptButton = _saveButton;
        CancelButton = cancelButton;

        SelectMatchingPreset(UpdatedConfig.GetEffectiveApiBaseUrl());
        UpdateApiKeyPlaceholder();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (string.IsNullOrWhiteSpace(_apiKeyBox.Text))
        {
            _apiKeyBox.Focus();
        }
    }

    private static Label CreateRowLabel(string text, Func<int, int> scale) => new()
    {
        Text = text,
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        Margin = new Padding(0, scale(6), scale(10), scale(6)),
    };

    private void SelectMatchingPreset(string baseUrl)
    {
        _suppressPresetEvent = true;
        try
        {
            var normalized = baseUrl.Trim().TrimEnd('/');
            for (var i = 0; i < VlmPresets.All.Count; i++)
            {
                var p = VlmPresets.All[i];
                if (!string.IsNullOrEmpty(p.ApiBaseUrl) &&
                    p.ApiBaseUrl.TrimEnd('/').Equals(normalized, StringComparison.OrdinalIgnoreCase))
                {
                    _presetCombo.SelectedIndex = i;
                    _hintLabel.Text = p.Hint;
                    return;
                }
            }

            var customIdx = VlmPresets.All.Count - 1;
            _presetCombo.SelectedIndex = customIdx;
            _hintLabel.Text = VlmPresets.All[customIdx].Hint;
        }
        finally
        {
            _suppressPresetEvent = false;
        }
    }

    private void OnPresetChanged(object? sender, EventArgs e)
    {
        if (_suppressPresetEvent)
        {
            return;
        }

        var idx = _presetCombo.SelectedIndex;
        if (idx < 0 || idx >= VlmPresets.All.Count)
        {
            return;
        }

        var preset = VlmPresets.All[idx];
        _hintLabel.Text = preset.Hint;
        if (!string.IsNullOrEmpty(preset.ApiBaseUrl))
        {
            _baseUrlBox.Text = preset.ApiBaseUrl;
            _modelBox.Text = preset.DefaultModel;
        }

        UpdateApiKeyPlaceholder();
    }

    private void UpdateApiKeyPlaceholder()
    {
        var probe = BuildDraftConfig();
        probe.ApiKey = string.Empty;
        _ = probe.GetEffectiveApiKey(out var envName);
        _apiKeyBox.PlaceholderText = !string.IsNullOrEmpty(envName)
            ? Strings.EnvKeyPlaceholder(envName)
            : Strings.ApiKeyPlaceholder;
    }

    private AppConfig BuildDraftConfig()
    {
        var draft = UpdatedConfig.Clone();
        draft.ApiBaseUrl = _baseUrlBox.Text.Trim();
        draft.ApiKey = _apiKeyBox.Text.Trim();
        draft.Model = _modelBox.Text.Trim();
        draft.EnableThinking = _thinkingCheck.Checked;
        draft.Hotkey = _hotkeyRecorder.Binding.ToString();
        draft.ShowToast = _showToastCheck.Checked;
        return draft;
    }

    private async void OnTestConnectionAsync(object? sender, EventArgs e)
    {
        _testCts?.Cancel();
        _testCts?.Dispose();
        _testCts = new CancellationTokenSource();

        var draft = BuildDraftConfig();
        draft.Normalize();

        _testButton.Enabled = false;
        _testButton.Text = Strings.BtnTesting;
        _statusLabel.ForeColor = Color.FromArgb(71, 85, 105);
        _statusLabel.Text = Strings.BtnTesting;

        try
        {
            using var sample = CreateTestBitmap("SnapText-OK");
            var sw = Stopwatch.StartNew();
            var result = await _ocrService.RecognizeAsync(sample, draft, _testCts.Token);
            sw.Stop();

            _statusLabel.ForeColor = Color.FromArgb(21, 128, 61);
            _statusLabel.Text = Strings.TestSuccess(sw.ElapsedMilliseconds, result);
        }
        catch (OperationCanceledException)
        {
            // Form closing or superseded test click
        }
        catch (Exception ex)
        {
            _statusLabel.ForeColor = Color.FromArgb(185, 28, 28);
            _statusLabel.Text = Strings.TestFailed(ex.Message);
        }
        finally
        {
            if (!IsDisposed)
            {
                _testButton.Enabled = true;
                _testButton.Text = Strings.BtnTestConnection;
            }
        }
    }

    private void OnSaveClicked(object? sender, EventArgs e)
    {
        var draft = BuildDraftConfig();
        draft.Normalize();
        draft.TrySave(_configPath);

        UpdatedConfig = draft;
        DialogResult = DialogResult.OK;
        Close();
    }

    private static Bitmap CreateTestBitmap(string text)
    {
        var bmp = new Bitmap(220, 56, PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.White);
        using var font = new Font("Consolas", 18f, FontStyle.Bold, GraphicsUnit.Pixel);
        g.DrawString(text, font, Brushes.Black, new PointF(18f, 16f));
        return bmp;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _testCts?.Cancel();
            _testCts?.Dispose();
            _testCts = null;
        }

        base.Dispose(disposing);
    }
}
