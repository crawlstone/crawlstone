using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Search.Options;
using Crawlstone.Engine.Search.Pipeline;
using Crawlstone.Engine.Search.Results;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Search.Support;
using Microsoft.Extensions.Logging.Abstractions;

namespace Crawlstone.Engine.Tests.Search.Pipeline;

public class HitScraperTests : UnitTestBase
{
    private static readonly Caller Caller = new(CallerKind.User, null, "Anna Gruber");

    [Fact]
    public async Task Given_A_Scrape_That_Is_Cancelled_Within_Only_Its_Hit_Fails()
    {
        // Arrange
        var scraper = new FakeScraper
        {
            Answer = (request, _) => request.Url.AbsolutePath == "/broken"
                ? throw new OperationCanceledException()
                : Task.FromResult(FakeScraper.PageOf(request.Url))
        };

        // Act
        var result = await ScrapeAsync(scraper, new(), "https://a.test/broken", "https://a.test/fine");

        // Assert
        result.Web[0].Page.Should().BeNull();
        result.Web[1].Page.Should().NotBeNull();
        result.Warnings.Should().Equal("Could not scrape https://a.test/broken: It failed unexpectedly.");
    }

    [Fact]
    public async Task Given_A_Caller_That_Leaves_The_Scraping_Is_Cancelled()
    {
        // Arrange
        using var caller = new CancellationTokenSource();
        var scraper = new FakeScraper
        {
            Answer = async (_, token) =>
            {
                await caller.CancelAsync();
                token.ThrowIfCancellationRequested();
                throw new InvalidOperationException();
            }
        };

        // Act
        var scrape = () => ScrapeAsync(scraper, new(), caller.Token, "https://a.test/1");

        // Assert
        await scrape.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task Scrapes_No_More_Hits_At_Once_Than_The_Setting_Allows()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var full = new TaskCompletionSource();
        var running = 0;
        var scraper = new FakeScraper
        {
            Answer = async (request, _) =>
            {
                if (Interlocked.Increment(ref running) == 2) full.TrySetResult();
                await gate.Task;
                return FakeScraper.PageOf(request.Url);
            }
        };
        var options = new SearchOptions
        {
            ScrapeConcurrency = 2
        };

        // Act
        var scrape = ScrapeAsync(scraper, options, "https://a.test/1", "https://a.test/2", "https://a.test/3");
        await full.Task.WaitAsync(Ct);
        var atOnce = Volatile.Read(ref running);
        gate.SetResult();
        var result = await scrape;

        // Assert
        atOnce.Should().Be(2);
        result.Web.Should().OnlyContain(hit => hit.Page != null);
    }

    private Task<SearchResult> ScrapeAsync(IScraper scraper, SearchOptions options, params string[] urls) =>
        ScrapeAsync(scraper, options, Ct, urls);

    private static async Task<SearchResult> ScrapeAsync(
        IScraper scraper, SearchOptions options, CancellationToken cancellationToken, params string[] urls)
    {
        var monitor = new OptionsMonitorStub<SearchOptions>(options);
        var hits = new HitScraper(scraper, monitor, NullLogger<HitScraper>.Instance);
        var found = new SearchResult
        {
            Web = [.. urls.Select((url, index) => new WebHit(index + 1, url, "Titel", null))],
            Provider = SearchProviderKind.SearXng
        };
        var clock = new NetworkClock(TimeProvider.System);
        using var deadline = new Deadline(Timeouts.Fetch, clock, cancellationToken);

        return await hits.ScrapeAsync(found, new ScrapeOptions(), Caller, deadline);
    }
}
