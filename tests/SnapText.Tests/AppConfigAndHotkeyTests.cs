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
    [InlineData("Q")] // bare letter without modifier is rejected
    [InlineData("Ctrl+Alt")]
    [InlineData("Ctrl+Q+W")]
    [InlineData("Ctrl+NotARealKeyName")]
    public void HotkeyBinding_TryParse_InvalidInputs_ReturnFalse(string input)
    {
        Assert.False(HotkeyBinding.TryParse(input, out _));
    }

    [Fact]
    public void AppConfig_SaveAndLoad_RoundTripsAndClampsDuration()
    {
        var tempDir = Path.Combine(AppContext.BaseDirectory, "test-config-" + Guid.NewGuid().ToString("N"));
        var configPath = Path.Combine(tempDir, "config.json");
        try
        {
            var cfg = new AppConfig
            {
                Hotkey = "Ctrl+Shift+X",
                ShowToast = false,
                ToastDurationMs = 50, // below 500 minimum -> should clamp to 500 on load
            };
            Assert.True(cfg.TrySave(configPath));

            var loaded = AppConfig.LoadOrCreate(configPath);
            Assert.Equal("Ctrl+Shift+X", loaded.Hotkey);
            Assert.False(loaded.ShowToast);
            Assert.Equal(500, loaded.ToastDurationMs);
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
