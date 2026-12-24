using System.Text.Json;
using Crawlstone.Engine.Features.Searching;
using Crawlstone.Engine.Infrastructure.Json;

namespace Crawlstone.Engine.Tests.Features.Searching;

public class LoggedSearchTests : UnitTestBase
{
    [Fact]
    public void Given_What_A_Search_Takes_It_Is_Kept_As_Sent()
    {
        // Arrange
        var request = new SearchRequest
        {
            Query = "zirbe",
            Country = "AT",
            Language = "de-AT",
            IncludeDomains = ["Shop.example", "käse.example"],
            ExcludeDomains = ["b.example."]
        };

        // Act
        var logged = Read(LoggedSearch.Of(request));

        // Assert
        logged.Should().BeEquivalentTo(request);
    }

    [Fact]
    public void Given_What_No_Search_Takes_Only_The_Rest_Is_Kept()
    {
        // Arrange
        var request = new SearchRequest
        {
            Query = "zirbe",
            Country = "geheim",
            Language = "geheim: x",
            IncludeDomains = ["a.example", "anna:geheim@b.example"],
            ExcludeDomains = [null!, "https://b.example/geheim"]
        };

        // Act
        var logged = Read(LoggedSearch.Of(request));

        // Assert
        logged.Country.Should().Be("redacted");
        logged.Language.Should().Be("redacted");
        logged.IncludeDomains.Should().Equal("a.example", "redacted");
        logged.ExcludeDomains.Should().Equal("redacted", "redacted");
    }

    private static SearchRequest Read(string options) =>
        JsonSerializer.Deserialize<SearchRequest>(options, CrawlstoneJson.Options)!;
}
