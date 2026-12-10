namespace SnapText.Tests;

public sealed class TextPostProcessorTests
{
    [Fact]
    public void Process_NullOrEmptyBlocks_ReturnsEmptyString()
    {
        Assert.Equal(string.Empty, TextPostProcessor.Process((IEnumerable<OcrTextBlock>?)null));
        Assert.Equal(string.Empty, TextPostProcessor.Process([]));
        Assert.Equal(string.Empty, TextPostProcessor.Process([
            new OcrTextBlock("   ", 0, 0, 50, 20),
            new OcrTextBlock("\r\n", 0, 30, 50, 50),
        ]));
    }

    [Theory]
    [InlineData("有 效 期 ： 2026 年 11 月 16 日", "有效期：2026年11月16日")]
    [InlineData("兑 换 码 ： eWAq8tGm", "兑换码：eWAq8tGm")]
    [InlineData("模拟系统网址：  https://sim.csp.thusaac.com ", "模拟系统网址：https://sim.csp.thusaac.com")]
    [InlineData("CSP 模拟系统兑换码", "CSP模拟系统兑换码")]
    [InlineData("Press Ctrl+Alt+Q to copy text", "Press Ctrl+Alt+Q to copy text")]
    [InlineData("Hello   world   from   SnapText", "Hello world from SnapText")]
    public void CleanLineSpaces_RemovesCjkArtifactsWhilePreservingEnglishWordSpaces(string input, string expected)
    {
        var actual = TextPostProcessor.CleanLineSpaces(input);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Process_HorizontalBlocksOnSameLine_MergesLeftToRight()
    {
        // Deliberately pass right block before left block with slight vertical baseline difference
        var blocks = new[]
        {
            new OcrTextBlock("https://sim.csp.thusaac.com", MinX: 165, MinY: 102, MaxX: 430, MaxY: 120),
            new OcrTextBlock("模拟系统网址：", MinX: 40, MinY: 100, MaxX: 160, MaxY: 122),
        };

        var result = TextPostProcessor.Process(blocks);
        Assert.Equal("模拟系统网址：https://sim.csp.thusaac.com", result);
    }

    [Fact]
    public void Process_MultiLineUnorderedBlocks_GroupsAndSortsTopToBottom()
    {
        var blocks = new[]
        {
            new OcrTextBlock("https://example.org/redeem", MinX: 170, MinY: 181, MaxX: 410, MaxY: 201),
            new OcrTextBlock("eWAq8tGm", MinX: 120, MinY: 101, MaxX: 220, MaxY: 121),
            new OcrTextBlock("有效期：2026 年 11 月 16 日-2026 年 12 月 13 日", MinX: 40, MinY: 140, MaxX: 420, MaxY: 162),
            new OcrTextBlock("模拟系统网址：", MinX: 40, MinY: 180, MaxX: 165, MaxY: 202),
            new OcrTextBlock("兑换码：", MinX: 40, MinY: 100, MaxX: 115, MaxY: 122),
        };

        var result = TextPostProcessor.Process(blocks);
        var expected =
            "兑换码：eWAq8tGm\n" +
            "有效期：2026年11月16日-2026年12月13日\n" +
            "模拟系统网址：https://sim.csp.thusaac.com".Replace("sim.csp.thusaac.com", "example.org/redeem");

        Assert.Equal(expected, result);
    }
}
