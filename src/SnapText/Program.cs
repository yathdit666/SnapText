using System.Text;

namespace SnapText;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        // Headless CLI mode for automated verification & scripting:
        // SnapText.exe --ocr <imagePath> [--out <outputFile>] [--config <configPath>] [--api-key <key>] [--api-base <url>] [--model <model>]
        if (args.Length >= 2 && args[0].Equals("--ocr", StringComparison.OrdinalIgnoreCase))
        {
            return RunHeadlessOcr(args);
        }

        using var instanceMutex = new Mutex(true, @"Local\SnapText_SingleInstance_Mutex", out var createdNew);
        if (!createdNew)
        {
            ApplicationConfiguration.Initialize();
            MessageBox.Show(
                Strings.AlreadyRunningMessage,
                Strings.AppTitle,
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return 0;
        }

        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            ToastForm.ShowToast(Strings.ToastErrorTitle, e.Exception.Message, ToastKind.Error, 3500);
        };

        Application.Run(new TrayContext());
        GC.KeepAlive(instanceMutex);
        return 0;
    }

    private static int RunHeadlessOcr(string[] args)
    {
        var imagePath = args[1];
        string? outPath = null;
        string? configPath = null;
        string? apiKeyOverride = null;
        string? apiBaseOverride = null;
        string? modelOverride = null;

        for (var i = 2; i + 1 < args.Length; i += 2)
        {
            var flag = args[i];
            var val = args[i + 1];
            if (flag.Equals("--out", StringComparison.OrdinalIgnoreCase))
            {
                outPath = val;
            }
            else if (flag.Equals("--config", StringComparison.OrdinalIgnoreCase))
            {
                configPath = val;
            }
            else if (flag.Equals("--api-key", StringComparison.OrdinalIgnoreCase))
            {
                apiKeyOverride = val;
            }
            else if (flag.Equals("--api-base", StringComparison.OrdinalIgnoreCase))
            {
                apiBaseOverride = val;
            }
            else if (flag.Equals("--model", StringComparison.OrdinalIgnoreCase))
            {
                modelOverride = val;
            }
        }

        try
        {
            if (!File.Exists(imagePath))
            {
                WriteCliOutput(outPath, $"ERROR: File not found: {imagePath}");
                return 2;
            }

            Bitmap bitmap;
            try
            {
                bitmap = new Bitmap(imagePath);
            }
            catch (Exception ex)
            {
                WriteCliOutput(outPath, $"ERROR: Failed to decode image '{imagePath}': {ex.Message}");
                return 3;
            }

            using (bitmap)
            {
                var config = AppConfig.LoadOrCreate(configPath);
                if (!string.IsNullOrWhiteSpace(apiKeyOverride))
                {
                    config.ApiKey = apiKeyOverride;
                }
                if (!string.IsNullOrWhiteSpace(apiBaseOverride))
                {
                    config.ApiBaseUrl = apiBaseOverride;
                }
                if (!string.IsNullOrWhiteSpace(modelOverride))
                {
                    config.Model = modelOverride;
                }

                using var ocr = new OcrService();
                var text = ocr.RecognizeAsync(bitmap, config).GetAwaiter().GetResult();
                WriteCliOutput(outPath, text);
                return 0;
            }
        }
        catch (Exception ex)
        {
            WriteCliOutput(outPath, $"ERROR: {ex.Message}");
            return 1;
        }
    }

    private static void WriteCliOutput(string? outPath, string content)
    {
        if (!string.IsNullOrWhiteSpace(outPath))
        {
            var dir = Path.GetDirectoryName(outPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllText(outPath, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        }
        else
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.Write(content);
        }
    }
}
