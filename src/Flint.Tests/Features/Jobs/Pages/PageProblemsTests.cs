using Flint.Features.Jobs;
using Flint.Features.Jobs.Pages;

namespace Flint.Tests.Features.Jobs.Pages;

public class PageProblemsTests : UnitTestBase
{
    [Theory]
    [InlineData("timeout", "Timed out")]
    [InlineData("robots_denied", "Disallowed by robots.txt")]
    [InlineData("duplicate", "Same page as another")]
    [InlineData("out_of_scope", "Outside the crawl")]
    [InlineData("something_new", "Couldn't be scraped")]
    public void Given_A_Code_It_Is_Said_In_Words(string code, string words)
    {
        // Act
        var label = PageProblems.LabelOf(code);

        // Assert
        label.Should().Be(words);
    }

    [Fact]
    public void Given_A_Failed_Page_Its_Words_And_Sentence_Are_Said_Together()
    {
        // Arrange
        var page = new JobPageRow(
            Guid.Empty, 1, new Uri("https://shop.example/a"), JobPageState.Failed, null, null, null, "timeout",
            "The page took too long.");

        // Act
        var problem = PageProblems.Of(page);

        // Assert
        problem.Should().Be("Timed out. The page took too long.");
    }
}
