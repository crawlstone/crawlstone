using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Features.Playground.Pages;

namespace Crawlstone.Tests.Features.Playground.Pages;

public class SearchFailureWordsTests : UnitTestBase
{
    private static string MessageOf(string message) =>
        PlaygroundWords.MessageOf(new CrawlstoneError(ErrorCode.SearchUnavailable, message));

    [Fact]
    public void What_Follows_The_Opening_Stays()
    {
        // Act
        var said = MessageOf("Search is unavailable. SearXNG did not answer.");

        // Assert
        said.Should().Be("SearXNG did not answer.");
    }

    [Fact]
    public void Given_Nothing_Would_Remain_The_Whole_Message_Stays()
    {
        // Arrange
        const string message = "Search is unavailable. ";

        // Act
        var said = MessageOf(message);

        // Assert
        said.Should().Be(message);
    }
}
