using System.Reflection;

namespace SnapText;

public sealed record ModelPaths(
    string DetPath,
    string ClsPath,
    string RecPath,
    string KeysPath);

public static class ModelStore
{
    public const string DetFileName = "ch_PP-OCRv5_mobile_det.onnx";
    public const string ClsFileName = "ch_PP-LCNet_x0_25_textline_ori_cls_mobile.onnx";
    public const string RecFileName = "ch_PP-OCRv5_rec_mobile_infer.onnx";
    public const string KeysFileName = "ppocrv5_dict.txt";

    private static readonly string[] AllModelFiles =
    [
        DetFileName,
        ClsFileName,
        RecFileName,
        KeysFileName,
    ];

    public static string GetAppVersionString()
    {
        var asm = typeof(ModelStore).Assembly;
        var infoVersion = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(infoVersion))
        {
            var plusIdx = infoVersion.IndexOf('+');
            return plusIdx > 0 ? infoVersion[..plusIdx] : infoVersion;
        }

        return asm.GetName().Version?.ToString(3) ?? "0.1.0";
    }

    public static string GetDefaultCacheDirectory()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(localAppData, "SnapText", "models", GetAppVersionString());
    }

    public static ModelPaths EnsureModelsExtracted(string? targetDirectory = null)
    {
        var dir = string.IsNullOrWhiteSpace(targetDirectory)
            ? GetDefaultCacheDirectory()
            : targetDirectory;

        Directory.CreateDirectory(dir);

        using var mutex = new Mutex(false, @"Local\SnapText_ModelExtract_Mutex");
        var hasHandle = false;
        try
        {
            try
            {
                hasHandle = mutex.WaitOne(TimeSpan.FromSeconds(30));
            }
            catch (AbandonedMutexException)
            {
                hasHandle = true;
            }

            var assembly = typeof(ModelStore).Assembly;
            foreach (var fileName in AllModelFiles)
            {
                ExtractIfNeeded(assembly, fileName, Path.Combine(dir, fileName));
            }
        }
        finally
        {
            if (hasHandle)
            {
                mutex.ReleaseMutex();
            }
        }

        return new ModelPaths(
            DetPath: Path.Combine(dir, DetFileName),
            ClsPath: Path.Combine(dir, ClsFileName),
            RecPath: Path.Combine(dir, RecFileName),
            KeysPath: Path.Combine(dir, KeysFileName));
    }

    private static void ExtractIfNeeded(Assembly assembly, string fileName, string destinationPath)
    {
        var resourceName = $"models/{fileName}";
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded OCR model resource '{resourceName}' was not found.");

        if (File.Exists(destinationPath))
        {
            var existingInfo = new FileInfo(destinationPath);
            if (existingInfo.Length == stream.Length)
            {
                return;
            }
        }

        var tempPath = $"{destinationPath}.{Guid.NewGuid():N}.tmp";
        try
        {
            using (var outStream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.CopyTo(outStream);
            }

            File.Move(tempPath, destinationPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                try { File.Delete(tempPath); } catch { /* ignore cleanup failure */ }
            }
        }
    }
}
