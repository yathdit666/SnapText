namespace SnapText;

public static class TextPostProcessor
{
    public const string EmptySentinel = "[EMPTY]";

    public static string ProcessVlmOutput(string? rawText)
    {
        if (string.IsNullOrWhiteSpace(rawText))
        {
            return string.Empty;
        }

        var normalized = rawText
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');

        var trimmedOuter = normalized.Trim();
        if (trimmedOuter.Length == 0 ||
            trimmedOuter.Equals(EmptySentinel, StringComparison.OrdinalIgnoreCase) ||
            trimmedOuter.Equals("<EMPTY>", StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        var unwrapped = StripSingleOuterCodeFence(normalized);

        // Trim leading and trailing blank lines while preserving indentation inside multi-line code blocks
        var lines = unwrapped.Split('\n');
        var start = 0;
        while (start < lines.Length && string.IsNullOrWhiteSpace(lines[start]))
        {
            start++;
        }

        var end = lines.Length - 1;
        while (end >= start && string.IsNullOrWhiteSpace(lines[end]))
        {
            end--;
        }

        if (start > end)
        {
            return string.Empty;
        }

        if (start == end)
        {
            var single = lines[start].Trim();
            return single.Equals(EmptySentinel, StringComparison.OrdinalIgnoreCase)
                ? string.Empty
                : single;
        }

        var resultLines = new string[end - start + 1];
        for (var i = start; i <= end; i++)
        {
            resultLines[i - start] = lines[i].TrimEnd(' ', '\t');
        }

        var joined = string.Join("\n", resultLines);
        return joined.Trim().Equals(EmptySentinel, StringComparison.OrdinalIgnoreCase)
            ? string.Empty
            : joined;
    }

    internal static string StripSingleOuterCodeFence(string text)
    {
        var trimmed = text.Trim();
        if (!trimmed.StartsWith("```", StringComparison.Ordinal))
        {
            return text;
        }

        var firstNewline = trimmed.IndexOf('\n');
        if (firstNewline < 0)
        {
            // Single-line inline backticks like ```code```
            if (trimmed.Length >= 6 && trimmed.EndsWith("```", StringComparison.Ordinal))
            {
                return trimmed[3..^3].Trim();
            }

            return text;
        }

        var firstLine = trimmed[..firstNewline].Trim();
        // Opening fence must just be ``` or ```language (no spaces inside language tag)
        if (firstLine.Length > 3 && firstLine[3..].Contains('`'))
        {
            return text;
        }

        var lastNewline = trimmed.LastIndexOf('\n');
        if (lastNewline <= firstNewline)
        {
            // Only two lines: opening fence + closing fence (or content)
            var secondLine = trimmed[(firstNewline + 1)..].Trim();
            return secondLine == "```" ? string.Empty : text;
        }

        var lastLine = trimmed[(lastNewline + 1)..].Trim();
        if (lastLine != "```")
        {
            return text;
        }

        var inner = trimmed.Substring(firstNewline + 1, lastNewline - firstNewline - 1);

        // Only unwrap if there is no intermediate standalone ``` fence closing early inside
        var innerLines = inner.Split('\n');
        foreach (var line in innerLines)
        {
            if (line.Trim().StartsWith("```", StringComparison.Ordinal))
            {
                return text;
            }
        }

        return inner;
    }
}
