using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Features.Playground.Pages;

namespace Crawlstone.Tests.Features.Playground.Pages;

public class SearchFailureWordsTests : UnitTestBase
{
    private static string MessageOf(string message) =>
        PlaygroundWords.MessageOf(new CrawlstoneError(ErrorCode.SearchUnavailable, message));

    [Fact]
    public void Given_No_Reason_Between_One_Space_What_Follows_The_Opening_Stays()
    {
        // Act
        var said = MessageOf("Search is unavailable. Check the search settings.");

        // Assert
        said.Should().Be("Check the search settings.");
    }

    [Theory]
    [InlineData("Search is unavailable.  Check the search settings.")]
    [InlineData("Search is unavailable. ")]
    public void Given_Nothing_Would_Remain_The_Whole_Message_Stays(string message)
    {
        // Act
        var said = MessageOf(message);

        // Assert
        said.Should().Be(message);
    }
}
