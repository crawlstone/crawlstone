using Flint.Components.Ui.Primitives;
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

    [Theory]
    [InlineData(200, null, Tone.Success)]
    [InlineData(404, "The site has no such page. It answered HTTP 404.", Tone.Warning)]
    [InlineData(403, "The site refused access. It answered HTTP 403.", Tone.Warning)]
    [InlineData(500, "The site had an error. It answered HTTP 500.", Tone.Warning)]
    [InlineData(429, "The site answered HTTP 429.", Tone.Warning)]
    public void Given_A_Fetched_Page_The_Sites_Error_Is_Said(int status, string? words, Tone tone)
    {
        // Arrange
        var page = new JobPageRow(
            Guid.Empty, 1, new Uri("https://shop.example/a"), JobPageState.Completed, status, null, null, null, null);

        // Act
        var said = (PageProblems.Of(page), PageLooks.ToneOf(page));

        // Assert
        said.Should().Be((words, tone));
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
