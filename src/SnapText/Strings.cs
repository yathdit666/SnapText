using System.Globalization;

namespace SnapText;

public static class Strings
{
    public static bool IsChinese =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("zh", StringComparison.OrdinalIgnoreCase);

    public static string AppTitle => "SnapText";

    public static string TrayTooltip(string hotkey) =>
        IsChinese
            ? $"SnapText - 按 {hotkey} 框选识字 (VLM)"
            : $"SnapText - Press {hotkey} to capture text (VLM)";

    public static string MenuCapture(string hotkey) =>
        IsChinese
            ? $"截图识字 ({hotkey})"
            : $"Capture Text ({hotkey})";

    public static string MenuChangeHotkey(string hotkey) =>
        IsChinese
            ? $"修改快捷键 ({hotkey})..."
            : $"Change Hotkey ({hotkey})...";

    public static string MenuVlmSettings =>
        IsChinese ? "VLM 识别设置..." : "VLM Settings...";

    public static string MenuAutoStart =>
        IsChinese ? "开机自启" : "Launch at Startup";

    public static string MenuOpenConfig =>
        IsChinese ? "打开配置文件..." : "Open Config File...";

    public static string MenuAbout(string version) =>
        IsChinese ? $"关于 SnapText (v{version})" : $"About SnapText (v{version})";

    public static string MenuExit =>
        IsChinese ? "退出" : "Exit";

    public static string OverlayHint =>
        IsChinese
            ? "拖动鼠标框选要复制的文字 · Esc 或右键取消"
            : "Drag to select text to copy · Esc or Right-click to cancel";

    public static string ToastRecognizingTitle =>
        IsChinese ? "正在通过 VLM 识别..." : "Recognizing via VLM...";

    public static string ToastRecognizingBody(string model) =>
        IsChinese ? $"模型：{model}" : $"Model: {model}";

    public static string ToastCopiedTitle =>
        IsChinese ? "已复制到剪贴板" : "Copied to clipboard";

    public static string ToastHotkeyUpdatedTitle =>
        IsChinese ? "快捷键已更新" : "Hotkey updated";

    public static string ToastHotkeyUpdatedBody(string hotkey) =>
        IsChinese ? $"当前截图快捷键：{hotkey}" : $"Current capture shortcut: {hotkey}";

    public static string ToastNoTextTitle =>
        IsChinese ? "未识别到文字" : "No text recognized";

    public static string ToastNoTextBody =>
        IsChinese ? "所选区域未检测到可识别文本，剪贴板保持不变。" : "No recognizable text found in selection.";

    public static string ToastErrorTitle =>
        IsChinese ? "识别出错" : "OCR Error";

    public static string ToastClipboardError =>
        IsChinese ? "写入剪贴板失败，请重试。" : "Failed to write to clipboard. Please try again.";

    public static string HotkeyConflictTitle =>
        IsChinese ? "SnapText 快捷键冲突" : "SnapText Hotkey Conflict";

    public static string HotkeyConflictMessage(string hotkey, string configPath) =>
        IsChinese
            ? $"无法注册全局快捷键 {hotkey}（可能已被其他程序占用）。\n可右键托盘图标点击“修改快捷键...”更换其他组合键。\n配置文件：{configPath}"
            : $"Could not register global hotkey {hotkey} (already in use by another app).\nRight-click the tray icon and choose 'Change Hotkey...' to pick another shortcut.";

    public static string AlreadyRunningMessage =>
        IsChinese ? "SnapText 已在系统托盘中运行。" : "SnapText is already running in the system tray.";

    public static string AboutMessage(string version, string hotkey, string model, string configPath) =>
        IsChinese
            ? $"SnapText v{version}\n轻量级 VLM 视觉大模型截图识字复制工具\n\n当前快捷键：{hotkey}\n当前模型：{model}\n配置文件：{configPath}\n开源协议：MIT License"
            : $"SnapText v{version}\nLightweight VLM-powered screen-snip OCR clipboard tool\n\nCurrent Hotkey: {hotkey}\nCurrent Model: {model}\nConfig File: {configPath}\nLicense: MIT License";

    // Error messages
    public static string ErrorMissingApiKey =>
        IsChinese
            ? "未配置 VLM API Key。请在托盘菜单“VLM 识别设置...”中填写 API Key（或设置环境变量 DEEPSEEK_API_KEY）。"
            : "VLM API Key is not configured. Open 'VLM Settings...' from the tray menu or set DEEPSEEK_API_KEY.";

    public static string ErrorUnauthorized(string? detail) =>
        IsChinese
            ? $"API Key 无效或未授权 (HTTP 401)。请检查“VLM 识别设置...”中的密钥是否正确。{(string.IsNullOrWhiteSpace(detail) ? "" : $" ({detail})")}"
            : $"Invalid or unauthorized API Key (HTTP 401). Check your API key in VLM Settings.{(string.IsNullOrWhiteSpace(detail) ? "" : $" ({detail})")}";

    public static string ErrorInsufficientBalance(string? detail) =>
        IsChinese
            ? $"API 账户余额不足 (HTTP 402)，请前往服务商后台充值或检查额度。{(string.IsNullOrWhiteSpace(detail) ? "" : $" ({detail})")}"
            : $"Insufficient API account balance (HTTP 402).{(string.IsNullOrWhiteSpace(detail) ? "" : $" ({detail})")}";

    public static string ErrorDeepSeekModelHint(string model, string? detail) =>
        IsChinese
            ? $"请求被拒绝 (HTTP 400)：模型 '{model}' 可能不支持图片输入。DeepSeek 官方接口请将模型设为 deepseek-flash。{(string.IsNullOrWhiteSpace(detail) ? "" : $" ({detail})")}"
            : $"Bad request (HTTP 400): model '{model}' may not support vision. Use 'deepseek-flash' for DeepSeek official API.{(string.IsNullOrWhiteSpace(detail) ? "" : $" ({detail})")}";

    public static string ErrorApiStatus(int statusCode, string detail) =>
        IsChinese
            ? $"VLM 接口返回错误 (HTTP {statusCode})：{detail}"
            : $"VLM API error (HTTP {statusCode}): {detail}";

    public static string ErrorInvalidBaseUrl(string url) =>
        IsChinese
            ? $"API 地址格式无效：{url}"
            : $"Invalid API Base URL: {url}";

    public static string ErrorInvalidApiResponse(string detail) =>
        IsChinese
            ? $"无法解析 VLM 接口响应：{detail}"
            : $"Failed to parse VLM API response: {detail}";

    public static string ErrorRequestTimeout(int seconds) =>
        IsChinese
            ? $"VLM 识别请求超时（>{seconds} 秒），请检查网络连接或稍后重试。"
            : $"VLM recognition timed out after {seconds}s. Please check your network connection.";

    public static string ErrorNetworkFailure(string detail) =>
        IsChinese
            ? $"网络连接失败：{detail}"
            : $"Network request failed: {detail}";

    // Hotkey recorder & quick dialog
    public static string HotkeyDialogTitle =>
        IsChinese ? "SnapText - 修改截图快捷键" : "SnapText - Change Capture Hotkey";

    public static string HotkeyDialogPrompt =>
        IsChinese
            ? "请直接按下您想使用的新键盘组合键（按回车键即可保存）："
            : "Press your desired key combination directly on the keyboard (press Enter to save):";

    public static string HotkeyRecorderFocusedText(string current) =>
        IsChinese
            ? $"{current}  （请直接按下新快捷键...）"
            : $"{current}  (Press new shortcut...)";

    public static string HotkeyRecorderGuide =>
        IsChinese
            ? "支持 Ctrl / Alt / Shift / Win 组合键，或单按 F1~F12 / PrintScreen。"
            : "Supports Ctrl / Alt / Shift / Win combinations, or F1–F12 / PrintScreen.";

    public static string HotkeyRecorderInlineHint =>
        IsChinese
            ? "点击上方输入框后直接按键盘组合键即可录制，无需手动打字。"
            : "Click the box above and press the key combination directly.";

    public static string HotkeyRecordedReady(string hotkey) =>
        IsChinese
            ? $"已录制：{hotkey}（按回车或点击“保存”生效）"
            : $"Recorded: {hotkey} (press Enter or click Save to apply)";

    public static string HotkeyNeedModifierHint =>
        IsChinese
            ? "普通字母/数字请搭配 Ctrl、Alt、Shift 或 Win 一起按下（或单按 F1~F12 / PrintScreen）。"
            : "Combine regular keys with Ctrl, Alt, Shift, or Win (or press F1–F12 / PrintScreen).";

    public static string HotkeyUnsupportedKeyHint =>
        IsChinese
            ? "暂不支持该特殊按键，请尝试其他组合键。"
            : "This special key is not supported; please try another combination.";

    public static string BtnResetDefaultHotkey =>
        IsChinese ? "恢复默认" : "Reset Default";

    // Settings dialog
    public static string SettingsTitle =>
        IsChinese ? "SnapText - VLM 识别设置" : "SnapText - VLM Settings";

    public static string SettingsFirstRunBanner =>
        IsChinese
            ? "首次使用请填写您的 API Key（默认已配置 DeepSeek 官方视觉模型 deepseek-flash）。点击“保存”后将立即识别刚才框选的内容。"
            : "Enter your API Key to get started (pre-configured for DeepSeek Vision 'deepseek-flash'). Click Save to recognize your selection immediately.";

    public static string LabelPreset =>
        IsChinese ? "服务商预设：" : "Provider Preset:";

    public static string LabelApiBaseUrl =>
        IsChinese ? "API 接口地址：" : "API Base URL:";

    public static string LabelApiKey =>
        IsChinese ? "API Key：" : "API Key:";

    public static string LabelShowKey =>
        IsChinese ? "显示密钥" : "Show";

    public static string LabelModel =>
        IsChinese ? "视觉模型名称：" : "Vision Model:";

    public static string LabelEnableThinking =>
        IsChinese
            ? "开启深度思考模式（DeepSeek 推理增强；日常识字建议关闭以获得秒级响应）"
            : "Enable Thinking Mode (DeepSeek reasoning; keep unchecked for fast instant OCR)";

    public static string LabelHotkey =>
        IsChinese ? "全局截图快捷键：" : "Global Hotkey:";

    public static string LabelShowToast =>
        IsChinese ? "在屏幕右下角显示识别进度与结果提示" : "Show non-activating toast notifications";

    public static string EnvKeyPlaceholder(string envName) =>
        IsChinese
            ? $"留空将自动使用已检测到的环境变量 {envName}"
            : $"Leave empty to use detected env var {envName}";

    public static string ApiKeyPlaceholder =>
        IsChinese ? "粘贴您的 sk-... 密钥" : "Paste your sk-... API key";

    public static string BtnTestConnection =>
        IsChinese ? "测试连接" : "Test API";

    public static string BtnTesting =>
        IsChinese ? "测试中..." : "Testing...";

    public static string BtnSave =>
        IsChinese ? "保存" : "Save";

    public static string BtnCancel =>
        IsChinese ? "取消" : "Cancel";

    public static string TestSuccess(long elapsedMs, string recognized) =>
        IsChinese
            ? $"连接成功 ({elapsedMs} ms) · 识别测试输出：{recognized}"
            : $"Connected ({elapsedMs} ms) · Test output: {recognized}";

    public static string TestFailed(string message) =>
        IsChinese
            ? $"测试失败：{message}"
            : $"Test failed: {message}";
}
