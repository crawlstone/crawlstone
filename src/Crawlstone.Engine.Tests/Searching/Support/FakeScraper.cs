using Crawlstone.Engine.Fetching;
using Crawlstone.Engine.Scraping;
using Crawlstone.Engine.Security.Callers;

namespace Crawlstone.Engine.Tests.Searching.Support;

// A scraper that answers what the test says
internal sealed class FakeScraper : IScraper
{
    public required Func<ScrapeRequest, CancellationToken, Task<ScrapeResult>> Answer { get; init; }

    public Task<ScrapeResult> ScrapeAsync(
        ScrapeRequest request, Caller caller, ActionProgress progress, IScrapeSteps? steps,
        CancellationToken cancellationToken) =>
        Answer(request, cancellationToken);

    public static ScrapeResult PageOf(Uri url) =>
        new()
        {
            Id = Guid.Empty,
            Url = url,
            FinalUrl = url,
            StatusCode = 200,
            Fetch = new(FetchRung.Http, CacheStatus.Miss, null, TimeSpan.Zero, [])
        };
}
