using System.Windows.Forms;

namespace SnapText.Tests;

public sealed class AppConfigAndHotkeyTests
{
    [Theory]
    [InlineData("Ctrl+Alt+Q", HotkeyModifiers.Control | HotkeyModifiers.Alt, Keys.Q, "Ctrl+Alt+Q")]
    [InlineData("ctrl + shift + t", HotkeyModifiers.Control | HotkeyModifiers.Shift, Keys.T, "Ctrl+Shift+T")]
    [InlineData("Win+Shift+2", HotkeyModifiers.Win | HotkeyModifiers.Shift, Keys.D2, "Shift+Win+2")]
    [InlineData("F9", HotkeyModifiers.None, Keys.F9, "F9")]
    [InlineData("PrintScreen", HotkeyModifiers.None, Keys.PrintScreen, "PrintScreen")]
    public void HotkeyBinding_TryParse_ValidInputs(
        string input,
        HotkeyModifiers expectedMods,
        Keys expectedKey,
        string expectedCanonical)
    {
        Assert.True(HotkeyBinding.TryParse(input, out var binding));
        Assert.Equal(expectedMods, binding.Modifiers);
        Assert.Equal(expectedKey, binding.Key);
        Assert.Equal(expectedCanonical, binding.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Q")]
    [InlineData("Ctrl+Alt")]
    [InlineData("Ctrl+Q+W")]
    [InlineData("Ctrl+NotARealKeyName")]
    public void HotkeyBinding_TryParse_InvalidInputs_ReturnFalse(string input)
    {
        Assert.False(HotkeyBinding.TryParse(input, out _));
    }

    [Fact]
    public void AppConfig_DefaultsToDeepSeekVisionFlash()
    {
        var cfg = new AppConfig();
        Assert.Equal("https://api.deepseek.com", cfg.GetEffectiveApiBaseUrl());
        Assert.Equal("deepseek-flash", cfg.GetEffectiveModel());
        Assert.False(cfg.EnableThinking);
        Assert.True(cfg.RequiresApiKey());
    }

    [Fact]
    public void AppConfig_RequiresApiKey_FalseForLocalhostOllama()
    {
        var cfg = new AppConfig
        {
            ApiBaseUrl = "http://localhost:11434/v1",
            Model = "qwen2.5vl",
        };
        Assert.False(cfg.RequiresApiKey());
        Assert.True(cfg.HasUsableCredentials());
    }

    [Fact]
    public void AppConfig_SaveAndLoad_RoundTripsVlmSettingsAndUpgradesLegacyConfig()
    {
        var tempDir = Path.Combine(AppContext.BaseDirectory, "test-config-" + Guid.NewGuid().ToString("N"));
        var configPath = Path.Combine(tempDir, "config.json");
        var legacyPath = Path.Combine(tempDir, "legacy.json");
        try
        {
            var cfg = new AppConfig
            {
                Hotkey = "Ctrl+Shift+X",
                ShowToast = false,
                ToastDurationMs = 50,
                ApiBaseUrl = "https://api.deepseek.com",
                ApiKey = "sk-test-123",
                Model = "deepseek-flash",
                EnableThinking = true,
                TimeoutSeconds = 2,
            };
            Assert.True(cfg.TrySave(configPath));

            var loaded = AppConfig.LoadOrCreate(configPath);
            Assert.Equal("Ctrl+Shift+X", loaded.Hotkey);
            Assert.False(loaded.ShowToast);
            Assert.Equal(500, loaded.ToastDurationMs);
            Assert.Equal("sk-test-123", loaded.ApiKey);
            Assert.Equal("deepseek-flash", loaded.Model);
            Assert.True(loaded.EnableThinking);
            Assert.Equal(5, loaded.TimeoutSeconds);

            // Legacy v0.1.0 config without VLM fields should seamlessly populate DeepSeek defaults
            File.WriteAllText(legacyPath, """{"Hotkey":"Alt+Q","ShowToast":true,"ToastDurationMs":1500}""");
            var upgraded = AppConfig.LoadOrCreate(legacyPath);
            Assert.Equal("Alt+Q", upgraded.Hotkey);
            Assert.Equal("https://api.deepseek.com", upgraded.GetEffectiveApiBaseUrl());
            Assert.Equal("deepseek-flash", upgraded.GetEffectiveModel());
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }
}
