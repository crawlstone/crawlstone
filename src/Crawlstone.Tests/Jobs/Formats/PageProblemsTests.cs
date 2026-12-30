using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Dashboard.Jobs.Formats;
using Crawlstone.Ui.Primitives;

namespace Crawlstone.Tests.Jobs.Formats;

public class PageProblemsTests : UnitTestBase
{
    [Theory]
    [InlineData("timeout", "Timed out")]
    [InlineData("robots_denied", "Disallowed by robots.txt")]
    [InlineData("duplicate", "Same page as another")]
    [InlineData("external_link", "Outside the crawl")]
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

    [Theory]
    [InlineData(
        "connection_failed",
        "The page of docs.example did not load (ERR_EMPTY_RESPONSE)",
        "Connection failed. The page of docs.example did not load.")]
    [InlineData(
        "robots_denied",
        "robots.txt of docs.example does not allow this page.",
        "robots.txt of docs.example does not allow this page.")]
    public void Given_A_Stored_Sentence_It_Is_Said_Once_And_Without_The_Browsers_Code(
        string code, string error, string words)
    {
        // Arrange
        var page = new JobPageRow(
            new Guid("0194e000-0000-7000-8000-000000000031"), 1, new Uri("https://docs.example/a"),
            JobPageState.Failed, null, null, null, code, error);

        // Act
        var problem = PageProblems.Of(page);

        // Assert
        problem.Should().Be(words);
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
