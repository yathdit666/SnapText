using System.Text.Json;
using System.Text.Json.Serialization;

namespace SnapText;

[Flags]
public enum HotkeyModifiers : uint
{
    None = 0,
    Alt = 0x0001,
    Control = 0x0002,
    Shift = 0x0004,
    Win = 0x0008,
}

public readonly record struct HotkeyBinding(HotkeyModifiers Modifiers, Keys Key)
{
    public static HotkeyBinding Default => new(HotkeyModifiers.Control | HotkeyModifiers.Alt, Keys.Q);

    public override string ToString()
    {
        var parts = new List<string>(5);
        if (Modifiers.HasFlag(HotkeyModifiers.Control)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(HotkeyModifiers.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(HotkeyModifiers.Shift)) parts.Add("Shift");
        if (Modifiers.HasFlag(HotkeyModifiers.Win)) parts.Add("Win");
        parts.Add(FormatKeyName(Key));
        return string.Join("+", parts);
    }

    public static bool TryParse(string? text, out HotkeyBinding binding)
    {
        binding = Default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var tokens = text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (tokens.Length == 0)
        {
            return false;
        }

        var mods = HotkeyModifiers.None;
        var key = Keys.None;

        foreach (var token in tokens)
        {
            switch (token.ToUpperInvariant())
            {
                case "CTRL":
                case "CONTROL":
                    mods |= HotkeyModifiers.Control;
                    continue;
                case "ALT":
                    mods |= HotkeyModifiers.Alt;
                    continue;
                case "SHIFT":
                    mods |= HotkeyModifiers.Shift;
                    continue;
                case "WIN":
                case "WINDOWS":
                case "SUPER":
                    mods |= HotkeyModifiers.Win;
                    continue;
            }

            if (key != Keys.None)
            {
                // Multiple non-modifier keys are invalid
                return false;
            }

            if (!TryParseKeyToken(token, out key) || key == Keys.None)
            {
                return false;
            }
        }

        if (key == Keys.None)
        {
            return false;
        }

        // Require at least one modifier unless it is a function key (F1-F24) or PrintScreen
        var isStandaloneAllowed = (key >= Keys.F1 && key <= Keys.F24) || key == Keys.PrintScreen;
        if (mods == HotkeyModifiers.None && !isStandaloneAllowed)
        {
            return false;
        }

        binding = new HotkeyBinding(mods, key);
        return true;
    }

    private static bool TryParseKeyToken(string token, out Keys key)
    {
        if (token.Length == 1 && char.IsAsciiDigit(token[0]))
        {
            key = Keys.D0 + (token[0] - '0');
            return true;
        }

        if (token.Equals("PrtSc", StringComparison.OrdinalIgnoreCase) ||
            token.Equals("PrintScreen", StringComparison.OrdinalIgnoreCase))
        {
            key = Keys.PrintScreen;
            return true;
        }

        if (Enum.TryParse(token, ignoreCase: true, out key))
        {
            // Disallow modifier enum flags as the main key
            if (key is Keys.Control or Keys.ControlKey or Keys.Alt or Keys.Menu or Keys.Shift or Keys.ShiftKey)
            {
                key = Keys.None;
                return false;
            }

            return true;
        }

        return false;
    }

    private static string FormatKeyName(Keys key)
    {
        if (key >= Keys.D0 && key <= Keys.D9)
        {
            return ((char)('0' + (key - Keys.D0))).ToString();
        }

        return key.ToString();
    }
}

public sealed class AppConfig
{
    public string Hotkey { get; set; } = "Ctrl+Alt+Q";
    public bool ShowToast { get; set; } = true;
    public int ToastDurationMs { get; set; } = 1500;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    public static string GetDefaultConfigPath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(appData, "SnapText", "config.json");
    }

    public HotkeyBinding GetEffectiveHotkey(out bool isFallback)
    {
        if (HotkeyBinding.TryParse(Hotkey, out var parsed))
        {
            isFallback = false;
            return parsed;
        }

        isFallback = true;
        return HotkeyBinding.Default;
    }

    public static AppConfig LoadOrCreate(string? customPath = null)
    {
        var path = string.IsNullOrWhiteSpace(customPath) ? GetDefaultConfigPath() : customPath;
        try
        {
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                var loaded = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions);
                if (loaded is not null)
                {
                    loaded.ToastDurationMs = Math.Clamp(loaded.ToastDurationMs, 500, 10_000);
                    if (string.IsNullOrWhiteSpace(loaded.Hotkey))
                    {
                        loaded.Hotkey = "Ctrl+Alt+Q";
                    }

                    return loaded;
                }
            }
        }
        catch
        {
            // Fall back to defaults if JSON is malformed
            return new AppConfig();
        }

        var config = new AppConfig();
        config.TrySave(path);
        return config;
    }

    public bool TrySave(string? customPath = null)
    {
        var path = string.IsNullOrWhiteSpace(customPath) ? GetDefaultConfigPath() : customPath;
        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var json = JsonSerializer.Serialize(this, JsonOptions);
            File.WriteAllText(path, json);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
