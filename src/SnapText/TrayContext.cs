using System.Diagnostics;

namespace SnapText;

public sealed class TrayContext : ApplicationContext
{
    private readonly SynchronizationContext _uiContext;
    private readonly OcrService _ocrService;
    private readonly HotkeyWindow _hotkeyWindow;
    private readonly Icon _trayIcon;
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _menu;
    private readonly ToolStripMenuItem _captureItem;
    private readonly ToolStripMenuItem _autoStartItem;
    private readonly string _configPath;
    private readonly string _version;
    private FileSystemWatcher? _configWatcher;

    private AppConfig _config;
    private HotkeyBinding _activeBinding;
    private bool _isCapturing;
    private bool _disposed;

    public TrayContext()
    {
        _uiContext = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        _version = ModelStore.GetAppVersionString();
        _configPath = AppConfig.GetDefaultConfigPath();
        _config = AppConfig.LoadOrCreate(_configPath);
        _activeBinding = _config.GetEffectiveHotkey(out _);

        _ocrService = new OcrService();
        _hotkeyWindow = new HotkeyWindow();
        _hotkeyWindow.HotkeyPressed += OnHotkeyPressed;

        _menu = new ContextMenuStrip();
        _captureItem = new ToolStripMenuItem(Strings.MenuCapture(_activeBinding.ToString()))
        {
            Font = new Font(_menu.Font, FontStyle.Bold),
        };
        _captureItem.Click += async (_, _) =>
        {
            // Give the context menu time to close cleanly before capturing screen
            await Task.Delay(150);
            await CaptureAndRecognizeAsync();
        };

        _autoStartItem = new ToolStripMenuItem(Strings.MenuAutoStart)
        {
            CheckOnClick = false,
            Checked = AutoStart.IsEnabled(),
        };
        _autoStartItem.Click += OnToggleAutoStart;

        var openConfigItem = new ToolStripMenuItem(Strings.MenuOpenConfig);
        openConfigItem.Click += OnOpenConfig;

        var aboutItem = new ToolStripMenuItem(Strings.MenuAbout(_version));
        aboutItem.Click += OnShowAbout;

        var exitItem = new ToolStripMenuItem(Strings.MenuExit);
        exitItem.Click += (_, _) => ExitThread();

        _menu.Items.Add(_captureItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(_autoStartItem);
        _menu.Items.Add(openConfigItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(aboutItem);
        _menu.Items.Add(exitItem);
        _menu.Opening += (_, _) => _autoStartItem.Checked = AutoStart.IsEnabled();

        _trayIcon = TrayIconFactory.CreateTrayIcon();
        _notifyIcon = new NotifyIcon
        {
            Icon = _trayIcon,
            Text = TruncateNotifyText(Strings.TrayTooltip(_activeBinding.ToString())),
            ContextMenuStrip = _menu,
            Visible = true,
        };
        _notifyIcon.DoubleClick += async (_, _) => await CaptureAndRecognizeAsync();

        RegisterCurrentHotkey(showBalloonOnConflict: true);
        SetupConfigWatcher();

        // Warm up RapidOCR / ONNX Runtime asynchronously so first hotkey capture is instant
        _ = WarmUpSafeAsync();
    }

    private async Task WarmUpSafeAsync()
    {
        try
        {
            await _ocrService.WarmUpAsync();
        }
        catch
        {
            // Deferred to actual capture attempt so the user gets visible error feedback if models fail
        }
    }

    private void RegisterCurrentHotkey(bool showBalloonOnConflict)
    {
        _activeBinding = _config.GetEffectiveHotkey(out _);
        var display = _activeBinding.ToString();
        _captureItem.Text = Strings.MenuCapture(display);
        _notifyIcon.Text = TruncateNotifyText(Strings.TrayTooltip(display));

        if (!_hotkeyWindow.Register(_activeBinding) && showBalloonOnConflict)
        {
            _notifyIcon.ShowBalloonTip(
                timeout: 4500,
                tipTitle: Strings.HotkeyConflictTitle,
                tipText: Strings.HotkeyConflictMessage(display, _configPath),
                tipIcon: ToolTipIcon.Warning);
        }
    }

    private void SetupConfigWatcher()
    {
        try
        {
            var dir = Path.GetDirectoryName(_configPath);
            var file = Path.GetFileName(_configPath);
            if (string.IsNullOrEmpty(dir) || string.IsNullOrEmpty(file))
            {
                return;
            }

            Directory.CreateDirectory(dir);
            _configWatcher = new FileSystemWatcher(dir, file)
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size,
                EnableRaisingEvents = true,
            };
            _configWatcher.Changed += OnConfigFileChanged;
            _configWatcher.Created += OnConfigFileChanged;
            _configWatcher.Renamed += OnConfigFileChanged;
        }
        catch
        {
            // Non-critical convenience feature
        }
    }

    private void OnConfigFileChanged(object sender, FileSystemEventArgs e)
    {
        _uiContext.Post(async _state =>
        {
            if (_disposed)
            {
                return;
            }

            // Brief debounce while editor finishes writing file
            await Task.Delay(150);
            if (_disposed)
            {
                return;
            }

            var previousHotkey = _activeBinding;
            _config = AppConfig.LoadOrCreate(_configPath);
            var nextHotkey = _config.GetEffectiveHotkey(out _);
            if (nextHotkey != previousHotkey || _hotkeyWindow.RegisteredBinding is null)
            {
                RegisterCurrentHotkey(showBalloonOnConflict: true);
            }
        }, null);
    }

    private async void OnHotkeyPressed(object? sender, EventArgs e)
    {
        await CaptureAndRecognizeAsync();
    }

    private async Task CaptureAndRecognizeAsync()
    {
        if (_isCapturing || _disposed)
        {
            return;
        }

        _isCapturing = true;
        try
        {
            using var captured = ScreenCapture.CaptureVirtualScreen();
            Rectangle selectedRegion;
            using (var overlay = new OverlayForm(captured))
            {
                if (overlay.ShowDialog() != DialogResult.OK)
                {
                    return;
                }

                selectedRegion = overlay.SelectedRegion;
            }

            using var crop = captured.CropSelection(selectedRegion);
            if (crop is null)
            {
                return;
            }

            var recognizedText = await _ocrService.RecognizeAsync(crop);
            if (string.IsNullOrWhiteSpace(recognizedText))
            {
                if (_config.ShowToast)
                {
                    ToastForm.ShowToast(
                        Strings.ToastNoTextTitle,
                        Strings.ToastNoTextBody,
                        ToastKind.Warning,
                        _config.ToastDurationMs);
                }

                return;
            }

            var copied = ClipboardHelper.TrySetText(recognizedText);
            if (!copied)
            {
                ToastForm.ShowToast(
                    Strings.ToastErrorTitle,
                    Strings.ToastClipboardError,
                    ToastKind.Error,
                    Math.Max(2500, _config.ToastDurationMs));
                return;
            }

            if (_config.ShowToast)
            {
                ToastForm.ShowToast(
                    Strings.ToastCopiedTitle,
                    recognizedText,
                    ToastKind.Success,
                    _config.ToastDurationMs);
            }
        }
        catch (Exception ex)
        {
            ToastForm.ShowToast(
                Strings.ToastErrorTitle,
                ex.Message,
                ToastKind.Error,
                3000);
        }
        finally
        {
            _isCapturing = false;
        }
    }

    private void OnToggleAutoStart(object? sender, EventArgs e)
    {
        var targetState = !AutoStart.IsEnabled();
        if (AutoStart.SetEnabled(targetState))
        {
            _autoStartItem.Checked = targetState;
        }
    }

    private void OnOpenConfig(object? sender, EventArgs e)
    {
        if (!File.Exists(_configPath))
        {
            _config.TrySave(_configPath);
        }

        try
        {
            Process.Start(new ProcessStartInfo(_configPath)
            {
                UseShellExecute = true,
            });
        }
        catch (Exception ex)
        {
            ToastForm.ShowToast(Strings.ToastErrorTitle, ex.Message, ToastKind.Error, 2500);
        }
    }

    private void OnShowAbout(object? sender, EventArgs e)
    {
        MessageBox.Show(
            Strings.AboutMessage(_version, _activeBinding.ToString(), _configPath),
            Strings.AppTitle,
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private static string TruncateNotifyText(string text) =>
        text.Length <= 63 ? text : text[..63];

    protected override void ExitThreadCore()
    {
        DisposeResources();
        base.ExitThreadCore();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            DisposeResources();
        }

        base.Dispose(disposing);
    }

    private void DisposeResources()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        if (_configWatcher is not null)
        {
            _configWatcher.EnableRaisingEvents = false;
            _configWatcher.Dispose();
            _configWatcher = null;
        }

        _hotkeyWindow.Dispose();
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _trayIcon.Dispose();
        _menu.Dispose();
        _ocrService.Dispose();
    }
}
