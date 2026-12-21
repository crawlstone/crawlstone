using Flint.Features.Fetching;

namespace Flint.Features.Scraping.Caching;

/// <summary>A page with where it came from; `CachedAt` is set for one from the cache.</summary>
internal sealed record ObtainedPage(FetchOutcome Outcome, CacheStatus Cache, DateTimeOffset? CachedAt = null);
