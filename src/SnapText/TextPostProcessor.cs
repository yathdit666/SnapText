using System.Text.RegularExpressions;
using RapidOcrNet;

namespace SnapText;

public readonly record struct OcrTextBlock(
    string Text,
    float MinX,
    float MinY,
    float MaxX,
    float MaxY)
{
    public float Width => Math.Max(0f, MaxX - MinX);
    public float Height => Math.Max(1f, MaxY - MinY);
    public float CenterY => (MinY + MaxY) * 0.5f;
}

public static partial class TextPostProcessor
{
    // CJK Unified Ideographs, Extension A, CJK Symbols & Punctuation, Halfwidth & Fullwidth Forms
    private const string CjkClass = @"[\u2E80-\u2FFF\u3000-\u303F\u3400-\u4DBF\u4E00-\u9FFF\uF900-\uFAFF\uFE30-\uFE4F\uFF01-\uFF60\uFFE0-\uFFE6]";

    [GeneratedRegex($"(?<={CjkClass})[ \\t]+(?={CjkClass})", RegexOptions.CultureInvariant)]
    private static partial Regex SpaceBetweenCjkRegex();

    [GeneratedRegex($"(?<={CjkClass})[ \\t]+(?=[A-Za-z0-9:/._#@%+\\-])", RegexOptions.CultureInvariant)]
    private static partial Regex SpaceAfterCjkBeforeAsciiRegex();

    [GeneratedRegex($"(?<=[A-Za-z0-9:/._#@%+\\-])[ \\t]+(?={CjkClass})", RegexOptions.CultureInvariant)]
    private static partial Regex SpaceAfterAsciiBeforeCjkRegex();

    [GeneratedRegex(@"[ \t]{2,}", RegexOptions.CultureInvariant)]
    private static partial Regex MultipleHorizontalSpacesRegex();

    public static string Process(OcrResult? result)
    {
        if (result?.TextBlocks is null || result.TextBlocks.Length == 0)
        {
            return string.Empty;
        }

        var mapped = new List<OcrTextBlock>(result.TextBlocks.Length);
        foreach (var block in result.TextBlocks)
        {
            if (block is null || string.IsNullOrWhiteSpace(block.Text))
            {
                continue;
            }

            float minX = 0f, minY = 0f, maxX = 0f, maxY = 0f;
            if (block.BoxPoints is { Length: > 0 } pts)
            {
                minX = pts[0].X;
                maxX = pts[0].X;
                minY = pts[0].Y;
                maxY = pts[0].Y;
                for (var i = 1; i < pts.Length; i++)
                {
                    if (pts[i].X < minX) minX = pts[i].X;
                    if (pts[i].X > maxX) maxX = pts[i].X;
                    if (pts[i].Y < minY) minY = pts[i].Y;
                    if (pts[i].Y > maxY) maxY = pts[i].Y;
                }
            }

            mapped.Add(new OcrTextBlock(block.Text, minX, minY, maxX, maxY));
        }

        return Process(mapped);
    }

    public static string Process(IEnumerable<OcrTextBlock>? blocks)
    {
        if (blocks is null)
        {
            return string.Empty;
        }

        var cleaned = new List<OcrTextBlock>();
        foreach (var block in blocks)
        {
            if (string.IsNullOrWhiteSpace(block.Text))
            {
                continue;
            }

            var text = block.Text.Replace("\r", string.Empty).Replace("\n", " ").Trim();
            if (text.Length > 0)
            {
                cleaned.Add(block with { Text = text });
            }
        }

        if (cleaned.Count == 0)
        {
            return string.Empty;
        }

        // Sort top-to-bottom by vertical center, then left-to-right
        cleaned.Sort(static (a, b) =>
        {
            var cmp = a.CenterY.CompareTo(b.CenterY);
            return cmp != 0 ? cmp : a.MinX.CompareTo(b.MinX);
        });

        var lines = new List<TextLineGroup>();
        foreach (var block in cleaned)
        {
            TextLineGroup? matchedLine = null;
            foreach (var line in lines)
            {
                if (line.BelongsOnSameLine(block))
                {
                    matchedLine = line;
                    break;
                }
            }

            if (matchedLine is not null)
            {
                matchedLine.Add(block);
            }
            else
            {
                lines.Add(new TextLineGroup(block));
            }
        }

        // Ensure lines themselves are ordered top-to-bottom
        lines.Sort(static (a, b) => a.AverageCenterY.CompareTo(b.AverageCenterY));

        var formattedLines = new List<string>(lines.Count);
        foreach (var line in lines)
        {
            line.Blocks.Sort(static (a, b) => a.MinX.CompareTo(b.MinX));
            var rawLine = string.Join(" ", line.Blocks.Select(static b => b.Text));
            var cleanedLine = CleanLineSpaces(rawLine);
            if (cleanedLine.Length > 0)
            {
                formattedLines.Add(cleanedLine);
            }
        }

        return string.Join("\n", formattedLines).Trim();
    }

    public static string CleanLineSpaces(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return string.Empty;
        }

        var s = line.Trim();
        s = MultipleHorizontalSpacesRegex().Replace(s, " ");
        s = SpaceBetweenCjkRegex().Replace(s, string.Empty);
        s = SpaceAfterCjkBeforeAsciiRegex().Replace(s, string.Empty);
        s = SpaceAfterAsciiBeforeCjkRegex().Replace(s, string.Empty);
        return s.Trim();
    }

    private sealed class TextLineGroup
    {
        public List<OcrTextBlock> Blocks { get; } = [];
        private float _sumCenterY;
        private float _sumHeight;
        private float _minY;
        private float _maxY;

        public TextLineGroup(OcrTextBlock initial)
        {
            _minY = initial.MinY;
            _maxY = initial.MaxY;
            Add(initial);
        }

        public float AverageCenterY => _sumCenterY / Blocks.Count;
        public float AverageHeight => _sumHeight / Blocks.Count;

        public bool BelongsOnSameLine(OcrTextBlock candidate)
        {
            var overlapTop = Math.Max(_minY, candidate.MinY);
            var overlapBottom = Math.Min(_maxY, candidate.MaxY);
            var overlap = Math.Max(0f, overlapBottom - overlapTop);
            var minHeight = Math.Max(1f, Math.Min(AverageHeight, candidate.Height));

            if (overlap / minHeight >= 0.5f)
            {
                return true;
            }

            var maxHeight = Math.Max(AverageHeight, candidate.Height);
            return Math.Abs(candidate.CenterY - AverageCenterY) <= maxHeight * 0.45f;
        }

        public void Add(OcrTextBlock block)
        {
            Blocks.Add(block);
            _sumCenterY += block.CenterY;
            _sumHeight += block.Height;
            if (block.MinY < _minY) _minY = block.MinY;
            if (block.MaxY > _maxY) _maxY = block.MaxY;
        }
    }
}
