using Crawlstone.Engine.Features.Fetching;

namespace Crawlstone.Engine.Features.Scraping.Caching;

// A page with where it came from; `CachedAt` is set for one from the cache
internal sealed record ObtainedPage(FetchOutcome Outcome, CacheStatus Cache, DateTimeOffset? CachedAt = null)
{
    // Whether a fetch with more time could have brought a better page
    public bool IsCutShort { get; init; }

    // Ends once the page is in the cache, if it goes there at all; never fails
    public Task Stored { get; init; } = Task.CompletedTask;

    // Whether the fetch found a page; one from the cache was found once
    public bool IsFound => CachedAt is not null || Outcome.HasPage;
}
