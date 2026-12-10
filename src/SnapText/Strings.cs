using System.Globalization;

namespace SnapText;

public static class Strings
{
    public static bool IsChinese =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("zh", StringComparison.OrdinalIgnoreCase);

    public static string AppTitle => "SnapText";

    public static string TrayTooltip(string hotkey) =>
        IsChinese
            ? $"SnapText - 按 {hotkey} 框选识字"
            : $"SnapText - Press {hotkey} to capture text";

    public static string MenuCapture(string hotkey) =>
        IsChinese
            ? $"截图识字 ({hotkey})"
            : $"Capture Text ({hotkey})";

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

    public static string ToastCopiedTitle =>
        IsChinese ? "已复制到剪贴板" : "Copied to clipboard";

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
            ? $"无法注册全局快捷键 {hotkey}（可能已被其他程序占用）。\n可在托盘菜单点击“打开配置文件”修改 Hotkey：\n{configPath}"
            : $"Could not register global hotkey {hotkey} (already in use by another app).\nUse 'Open Config File' in the tray menu to change Hotkey:\n{configPath}";

    public static string AlreadyRunningMessage =>
        IsChinese ? "SnapText 已在系统托盘中运行。" : "SnapText is already running in the system tray.";

    public static string AboutMessage(string version, string hotkey, string configPath) =>
        IsChinese
            ? $"SnapText v{version}\n离线截图框选 OCR 复制工具（基于 RapidOCR / PP-OCRv5）\n\n当前快捷键：{hotkey}\n配置文件：{configPath}\n开源协议：MIT License"
            : $"SnapText v{version}\nOffline screen-snip OCR clipboard tool (powered by RapidOCR / PP-OCRv5)\n\nCurrent Hotkey: {hotkey}\nConfig File: {configPath}\nLicense: MIT License";
}
