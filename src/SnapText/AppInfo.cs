using System.Reflection;

namespace SnapText;

public static class AppInfo
{
    public static string GetVersionString()
    {
        var asm = typeof(AppInfo).Assembly;
        var infoVersion = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(infoVersion))
        {
            var plusIdx = infoVersion.IndexOf('+');
            return plusIdx > 0 ? infoVersion[..plusIdx] : infoVersion;
        }

        return asm.GetName().Version?.ToString(3) ?? "0.2.0";
    }
}
