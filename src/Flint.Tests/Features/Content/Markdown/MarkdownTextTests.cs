using Flint.Features.Content.Markdown;

namespace Flint.Tests.Features.Content.Markdown;

public class MarkdownTextTests : UnitTestBase
{
    [Fact]
    public void Given_A_Long_Paragraph_Twice_In_A_Row_It_Is_Written_Once()
    {
        // Arrange
        const string caption = "The old pump house by the river, seen from the bridge in the spring of 1911.";

        // Act
        var tidy = MarkdownText.Tidy($"{caption}\n\n{caption}\n\nLa la.\n\nLa la.\n");

        // Assert
        tidy.Should().Be($"{caption}\n\nLa la.\n\nLa la.\n");
    }

    [Theory]
    [InlineData("a  \r\n\r\n\r\n\r\nb", "a\n\nb\n")]
    [InlineData("\n\n```\nx  \n\n\n```\n", "```\nx  \n\n\n```\n")]
    [InlineData("", "")]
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
    public void Given_Too_Much_Markdown_It_Is_Cut_Between_Blocks(string markdown, int bytes, string expected)
    {
        // Act
        var cut = MarkdownText.Cut(markdown, bytes);

        // Assert
        cut.Should().Be(expected);
    }
}
