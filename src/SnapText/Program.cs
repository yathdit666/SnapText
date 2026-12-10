using System.Text;
using SkiaSharp;

namespace SnapText;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        // Headless CLI mode for automated verification & scripting:
        // SnapText.exe --ocr <imagePath> [--out <outputFile>] [--models <modelDir>]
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
            ToastForm.ShowToast(Strings.ToastErrorTitle, e.Exception.Message, ToastKind.Error, 3000);
        };

        Application.Run(new TrayContext());
        GC.KeepAlive(instanceMutex);
        return 0;
    }

    private static int RunHeadlessOcr(string[] args)
    {
        var imagePath = args[1];
        string? outPath = null;
        string? modelDir = null;

        for (var i = 2; i + 1 < args.Length; i += 2)
        {
            if (args[i].Equals("--out", StringComparison.OrdinalIgnoreCase))
            {
                outPath = args[i + 1];
            }
            else if (args[i].Equals("--models", StringComparison.OrdinalIgnoreCase))
            {
                modelDir = args[i + 1];
            }
        }

        try
        {
            if (!File.Exists(imagePath))
            {
                WriteCliOutput(outPath, $"ERROR: File not found: {imagePath}");
                return 2;
            }

            using var skBitmap = SKBitmap.Decode(imagePath);
            if (skBitmap is null)
            {
                WriteCliOutput(outPath, $"ERROR: Failed to decode image: {imagePath}");
                return 3;
            }

            using var ocr = new OcrService(modelDir);
            var text = ocr.RecognizeAsync(skBitmap).GetAwaiter().GetResult();
            WriteCliOutput(outPath, text);
            return 0;
        }
        catch (Exception ex)
        {
            WriteCliOutput(outPath, $"ERROR: {ex}");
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
