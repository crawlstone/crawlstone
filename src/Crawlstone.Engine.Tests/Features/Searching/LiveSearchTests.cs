using Crawlstone.Engine.Features.Searching;
using Crawlstone.Engine.Tests.Features.Searching.Support;

namespace Crawlstone.Engine.Tests.Features.Searching;

// Asks a running SearXNG, which asks the internet; CRAWLSTONE_LIVE=1 switches them on
[Trait("Category", "Live")]
public class LiveSearchTests : UnitTestBase
{
    private const string Off = "Reaches the internet, set CRAWLSTONE_LIVE=1 to run it";

    public static bool IsLive => Environment.GetEnvironmentVariable("CRAWLSTONE_LIVE") == "1";

    [Theory(Skip = Off, SkipUnless = nameof(IsLive))]
    [InlineData("Web")]
    [InlineData("News")]
    [InlineData("Images")]
    public async Task Given_A_Running_SearXNG_A_Source_Has_Hits(string source)
    {
        // Arrange
        var address = Environment.GetEnvironmentVariable("CRAWLSTONE_LIVE_SEARXNG") ?? "http://127.0.0.1:8888";
        await using var site = await ProviderSite.StartAsync("");
        site.Options.Change(new() { SearXng = new() { BaseUrl = address } });

        // Act
        var result = await site.SearXng.SearchAsync(
            ProviderQueries.Of("open source database", Enum.Parse<SearchSource>(source)), Ct);

        // Assert
        result.Hits.Should().NotBeEmpty();
    }
}
