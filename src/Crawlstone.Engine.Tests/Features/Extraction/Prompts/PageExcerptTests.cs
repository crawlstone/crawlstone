using Crawlstone.Engine.Features.Extraction.Prompts;

namespace Crawlstone.Engine.Tests.Features.Extraction.Prompts;

public class PageExcerptTests : UnitTestBase
{
    [Theory]
    [InlineData("aaaa\n\nbbbb", 100, "aaaa\n\nbbbb", false)]
    [InlineData("aaaaaaaa\n\nbbbb", 3, "aaaaaaaa", true)]
    [InlineData("aaaaaaaa\nbbbbbbb", 3, "aaaaaaaa", true)]
    [InlineData("a\n\nbbbbbbbbbbbbbbb", 2, "a\n\nbbbbb", true)]
    [InlineData("漢字漢字", 2, "漢字", true)]
    [InlineData("😀😀", 3, "😀", true)]
    public void A_Page_Is_Cut_At_The_Last_Break_That_Fits(string page, int tokens, string kept, bool isCut)
    {
        // Act
        var excerpt = PageExcerpt.Of(page, tokens);

        // Assert
        excerpt.Text.Should().Be(kept);
        excerpt.IsCut.Should().Be(isCut);
    }
}
