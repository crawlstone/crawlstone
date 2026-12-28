using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;

namespace Crawlstone.Engine.Tests.Search.Support;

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
