using Crawlstone.Engine.Content.Markdown;

namespace Crawlstone.Engine.Tests.Content.Markdown;

public class MarkdownTextTests : UnitTestBase
{
    [Theory]
    [InlineData("![a](b)\n\n![a](b)\n", "![a](b)\n")]
    [InlineData("![a](b)\n\nThe well.\n\nThe well.\n", "![a](b)\n\nThe well.\n")]
    [InlineData("The well.\n\nThe well.\n", "The well.\n\nThe well.\n")]
    public void Given_An_Image_Or_Its_Caption_Twice_In_A_Row_It_Is_Written_Once(string markdown, string expected)
    {
        // Act
        var tidy = MarkdownText.Tidy(markdown);

        // Assert
        tidy.Should().Be(expected);
    }

    [Theory]
    [InlineData("a  \r\n\r\n\r\n\r\nb", "a\n\nb\n")]
    [InlineData("\n\n```\nx  \n\n\n```\n", "```\nx  \n\n\n```\n")]
    [InlineData("", "")]
    [InlineData("```a``b``` c  \n\n\nd  \n", "```a``b``` c\n\nd\n")]
    public void Given_Markdown_It_Is_Tidied_Outside_Code(string markdown, string expected)
    {
        // Act
        var tidy = MarkdownText.Tidy(markdown);

        // Assert
        tidy.Should().Be(expected);
    }

    [Theory]
    [InlineData("one\n\ntwo\n\nthree\n", 12, "one\n\ntwo\n")]
    [InlineData("a\n\n```\nb\n\nc\n```\n", 12, "a\n")]
    [InlineData("line one\nline two\n", 12, "line one\n")]
    [InlineData("äääää\n", 5, "ää\n")]
    [InlineData("short\n", 100, "short\n")]
    [InlineData("```json\n[1,2,3]\n```\n", 12, "```json\n[1,2\n")]
    [InlineData("```json\n[1,\n2,3]\n```\n", 13, "```json\n[1,\n")]
    public void Given_Too_Much_Markdown_It_Is_Cut_Between_Blocks(string markdown, int bytes, string expected)
    {
        // Act
        var cut = MarkdownText.Cut(markdown, bytes);

        // Assert
        cut.Should().Be(expected);
    }
}
