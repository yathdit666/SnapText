using System.Runtime.InteropServices;

namespace SnapText;

public static class ClipboardHelper
{
    public static bool TrySetText(string text, int maxRetries = 5, int retryDelayMs = 50)
    {
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        // Normalize line breaks to CRLF for universal Windows clipboard compatibility
        var normalized = text.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", Environment.NewLine);

        if (Thread.CurrentThread.GetApartmentState() == ApartmentState.STA)
        {
            return TrySetTextOnCurrentStaThread(normalized, maxRetries, retryDelayMs);
        }

        var succeeded = false;
        var staThread = new Thread(() =>
        {
            succeeded = TrySetTextOnCurrentStaThread(normalized, maxRetries, retryDelayMs);
        });
        staThread.SetApartmentState(ApartmentState.STA);
        staThread.IsBackground = true;
        staThread.Start();
        staThread.Join();
        return succeeded;
    }

    private static bool TrySetTextOnCurrentStaThread(string text, int maxRetries, int retryDelayMs)
    {
        var attempts = Math.Max(1, maxRetries);
        for (var i = 0; i < attempts; i++)
        {
            try
            {
                Clipboard.SetDataObject(text, copy: true, retryTimes: 2, retryDelay: 25);
                return true;
            }
            catch (ExternalException)
            {
                if (i + 1 < attempts)
                {
                    Thread.Sleep(retryDelayMs);
                }
            }
        }

        return false;
    }
}
