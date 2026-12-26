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

public sealed record VlmPreset(
    string Id,
    string DisplayNameZh,
    string DisplayNameEn,
    string ApiBaseUrl,
    string DefaultModel,
    string HintZh,
    string HintEn)
{
    public string DisplayName => Strings.IsChinese ? DisplayNameZh : DisplayNameEn;
    public string Hint => Strings.IsChinese ? HintZh : HintEn;
}

public static class VlmPresets
{
    public const string DefaultApiBaseUrl = "https://api.deepseek.com";
    public const string DefaultModel = "deepseek-flash";

    public static readonly IReadOnlyList<VlmPreset> All =
    [
        new(
            Id: "deepseek",
            DisplayNameZh: "DeepSeek 官方视觉 (deepseek-flash)",
            DisplayNameEn: "DeepSeek Official Vision (deepseek-flash)",
            ApiBaseUrl: "https://api.deepseek.com",
            DefaultModel: "deepseek-flash",
            HintZh: "DeepSeek 官方多模态模型请填 deepseek-flash（默认关闭深度思考以实现秒级识图）。",
            HintEn: "Use deepseek-flash for DeepSeek official vision (thinking disabled by default for fast OCR)."),
        new(
            Id: "qwen",
            DisplayNameZh: "阿里云百炼 / 通义千问 (qwen-vl-max)",
            DisplayNameEn: "Alibaba DashScope / Qwen-VL (qwen-vl-max)",
            ApiBaseUrl: "https://dashscope.aliyuncs.com/compatible-mode/v1",
            DefaultModel: "qwen-vl-max",
            HintZh: "支持 qwen-vl-max、qwen2.5-vl-72b-instruct、qwen-vl-ocr 等模型。",
            HintEn: "Supports qwen-vl-max, qwen2.5-vl-72b-instruct, qwen-vl-ocr, etc."),
        new(
            Id: "siliconflow",
            DisplayNameZh: "硅基流动 SiliconFlow (Qwen2.5-VL-72B)",
            DisplayNameEn: "SiliconFlow (Qwen2.5-VL-72B)",
            ApiBaseUrl: "https://api.siliconflow.cn/v1",
            DefaultModel: "Qwen/Qwen2.5-VL-72B-Instruct",
            HintZh: "也可填 Qwen/Qwen2.5-VL-7B-Instruct 或 deepseek-ai/DeepSeek-OCR 等视觉模型。",
            HintEn: "Also supports Qwen/Qwen2.5-VL-7B-Instruct, deepseek-ai/DeepSeek-OCR, etc."),
        new(
            Id: "gemini",
            DisplayNameZh: "Google Gemini (gemini-2.5-flash)",
            DisplayNameEn: "Google Gemini (gemini-2.5-flash)",
            ApiBaseUrl: "https://generativelanguage.googleapis.com/v1beta/openai",
            DefaultModel: "gemini-2.5-flash",
            HintZh: "使用 Google AI Studio 的 Gemini API Key（OpenAI 兼容端点）。",
            HintEn: "Uses Google AI Studio Gemini API key via its OpenAI-compatible endpoint."),
        new(
            Id: "openai",
            DisplayNameZh: "OpenAI (gpt-4o-mini)",
            DisplayNameEn: "OpenAI (gpt-4o-mini)",
            ApiBaseUrl: "https://api.openai.com/v1",
            DefaultModel: "gpt-4o-mini",
            HintZh: "支持 gpt-4o-mini、gpt-4o、gpt-4.1-mini 等多模态模型。",
            HintEn: "Supports gpt-4o-mini, gpt-4o, gpt-4.1-mini, and other vision models."),
        new(
            Id: "ollama",
            DisplayNameZh: "本地 Ollama (qwen2.5vl)",
            DisplayNameEn: "Local Ollama (qwen2.5vl)",
            ApiBaseUrl: "http://localhost:11434/v1",
            DefaultModel: "qwen2.5vl",
            HintZh: "本地运行无需填写 API Key（需先在 Ollama 拉取 qwen2.5vl 或 minicpm-v）。",
            HintEn: "No API key needed for localhost (pull qwen2.5vl or minicpm-v in Ollama first)."),
        new(
            Id: "custom",
            DisplayNameZh: "自定义 OpenAI 兼容接口",
            DisplayNameEn: "Custom OpenAI-Compatible Endpoint",
            ApiBaseUrl: string.Empty,
            DefaultModel: string.Empty,
            HintZh: "支持任意兼容 OpenAI /v1/chat/completions image_url 格式的接口地址。",
            HintEn: "Any endpoint supporting OpenAI /v1/chat/completions with image_url content blocks."),
    ];
}

public sealed class AppConfig
{
    public string Hotkey { get; set; } = "Ctrl+Alt+Q";
    public bool ShowToast { get; set; } = true;
    public int ToastDurationMs { get; set; } = 1500;

    public string ApiBaseUrl { get; set; } = VlmPresets.DefaultApiBaseUrl;
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = VlmPresets.DefaultModel;
    public bool EnableThinking { get; set; } = false;
    public string ImageDetail { get; set; } = "high";
    public int TimeoutSeconds { get; set; } = 45;
    public string CustomPrompt { get; set; } = string.Empty;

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

    public string GetEffectiveApiBaseUrl() =>
        string.IsNullOrWhiteSpace(ApiBaseUrl) ? VlmPresets.DefaultApiBaseUrl : ApiBaseUrl.Trim();

    public string GetEffectiveModel() =>
        string.IsNullOrWhiteSpace(Model) ? VlmPresets.DefaultModel : Model.Trim();

    public string GetEffectiveApiKey(out string? envVarName)
    {
        if (!string.IsNullOrWhiteSpace(ApiKey))
        {
            envVarName = null;
            return ApiKey.Trim();
        }

        var baseUrl = GetEffectiveApiBaseUrl();
        var candidates = new List<string>(6) { "SNAPTEXT_API_KEY" };

        if (baseUrl.Contains("deepseek", StringComparison.OrdinalIgnoreCase))
        {
            candidates.Add("DEEPSEEK_API_KEY");
        }
        else if (baseUrl.Contains("dashscope", StringComparison.OrdinalIgnoreCase))
        {
            candidates.Add("DASHSCOPE_API_KEY");
        }
        else if (baseUrl.Contains("siliconflow", StringComparison.OrdinalIgnoreCase))
        {
            candidates.Add("SILICONFLOW_API_KEY");
        }
        else if (baseUrl.Contains("generativelanguage.googleapis.com", StringComparison.OrdinalIgnoreCase))
        {
            candidates.Add("GEMINI_API_KEY");
        }

        candidates.Add("DEEPSEEK_API_KEY");
        candidates.Add("OPENAI_API_KEY");

        foreach (var name in candidates)
        {
            var value = Environment.GetEnvironmentVariable(name);
            if (!string.IsNullOrWhiteSpace(value))
            {
                envVarName = name;
                return value.Trim();
            }
        }

        envVarName = null;
        return string.Empty;
    }

    public bool RequiresApiKey()
    {
        if (Uri.TryCreate(GetEffectiveApiBaseUrl(), UriKind.Absolute, out var uri))
        {
            if (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
                uri.Host.Equals("::1", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    public bool HasUsableCredentials() =>
        !RequiresApiKey() || !string.IsNullOrWhiteSpace(GetEffectiveApiKey(out _));

    public AppConfig Clone() => new()
    {
        Hotkey = Hotkey,
        ShowToast = ShowToast,
        ToastDurationMs = ToastDurationMs,
        ApiBaseUrl = ApiBaseUrl,
        ApiKey = ApiKey,
        Model = Model,
        EnableThinking = EnableThinking,
        ImageDetail = ImageDetail,
        TimeoutSeconds = TimeoutSeconds,
        CustomPrompt = CustomPrompt,
    };

    public void Normalize()
    {
        ToastDurationMs = Math.Clamp(ToastDurationMs, 500, 10_000);
        TimeoutSeconds = Math.Clamp(TimeoutSeconds, 5, 180);
        if (string.IsNullOrWhiteSpace(Hotkey))
        {
            Hotkey = "Ctrl+Alt+Q";
        }
        if (string.IsNullOrWhiteSpace(ApiBaseUrl))
        {
            ApiBaseUrl = VlmPresets.DefaultApiBaseUrl;
        }
        if (string.IsNullOrWhiteSpace(Model))
        {
            Model = VlmPresets.DefaultModel;
        }
        if (string.IsNullOrWhiteSpace(ImageDetail))
        {
            ImageDetail = "high";
        }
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
                    loaded.Normalize();
                    return loaded;
                }
            }
        }
        catch
        {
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
            Normalize();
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
