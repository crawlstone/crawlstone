using Crawlstone.Engine.Features.Fetching;

namespace Crawlstone.Engine.Features.Scraping.Caching;

/// <summary>A page with where it came from; `CachedAt` is set for one from the cache.</summary>
internal sealed record ObtainedPage(FetchOutcome Outcome, CacheStatus Cache, DateTimeOffset? CachedAt = null)
{
    /// <summary>Whether a fetch with more time could have brought a better page.</summary>
    public bool IsCutShort { get; init; }

    /// <summary>Ends once the page is in the cache, if it goes there at all; never fails.</summary>
    public Task Stored { get; init; } = Task.CompletedTask;

    /// <summary>Whether the fetch found a page; one from the cache was found once.</summary>
    public bool IsFound => CachedAt is not null || Outcome.HasPage;
}
