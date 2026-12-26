namespace SnapText.Tests;

public sealed class TextPostProcessorTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \r\n  ")]
    [InlineData("[EMPTY]")]
    [InlineData("  [empty] \n")]
    [InlineData("<EMPTY>")]
    public void ProcessVlmOutput_EmptyOrSentinel_ReturnsEmptyString(string? input)
    {
        Assert.Equal(string.Empty, TextPostProcessor.ProcessVlmOutput(input));
    }

    [Fact]
    public void ProcessVlmOutput_UnwrapsSingleOuterMarkdownCodeFence()
    {
        const string wrapped = """
            ```bash
            1. chmod -u +x run.sh ; ln -s data.txt data-link.txt
            2. find /var/log -type f -name "*.log" -size -7
            3. cut -d ':' -f 7 /etc/passwd | wc -l | sort -n
            ```
            """;

        const string expected =
            "1. chmod -u +x run.sh ; ln -s data.txt data-link.txt\n" +
            "2. find /var/log -type f -name \"*.log\" -size -7\n" +
            "3. cut -d ':' -f 7 /etc/passwd | wc -l | sort -n";

        Assert.Equal(expected, TextPostProcessor.ProcessVlmOutput(wrapped));
    }

    [Fact]
    public void ProcessVlmOutput_PreservesIndentationInMultiLineCodeBlocks()
    {
        const string raw = "\r\ndef greet():\r\n    print(\"hello\")   \r\n    return True\t\r\n\r\n";
        const string expected = "def greet():\n    print(\"hello\")\n    return True";

        Assert.Equal(expected, TextPostProcessor.ProcessVlmOutput(raw));
    }

    [Fact]
    public void ProcessVlmOutput_SingleLineCodeOrUrl_TrimsSurroundingWhitespace()
    {
        Assert.Equal("eWAq8tGm", TextPostProcessor.ProcessVlmOutput("  eWAq8tGm  \r\n"));
        Assert.Equal("https://api.deepseek.com", TextPostProcessor.ProcessVlmOutput("```https://api.deepseek.com```"));
    }

    [Fact]
    public void ProcessVlmOutput_MultipleSeparateCodeFences_DoesNotCorruptMiddleContent()
    {
        const string multiBlock = "```sh\necho 1\n```\nSome note\n```sh\necho 2\n```";
        Assert.Equal(multiBlock, TextPostProcessor.ProcessVlmOutput(multiBlock));
    }
}
