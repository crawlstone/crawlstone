using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Scrape.Cache;

/// <summary>
/// How the page cache is used.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CacheOptions
{
    /// <summary>
    /// The oldest cached page to take, in milliseconds; 0 takes none.
    /// <c>null</c> takes the setting <c>Cache:DefaultMaxAgeHours</c>.
    /// The setting <c>Cache:MaxAgeDays</c> bounds it.
    /// </summary>
    public long? MaxAgeMs { get; init; }

    /// <summary>
    /// The age a cached page has to have at least, in milliseconds, <c>null</c> for none.
    /// When set, only the cache answers and nothing is fetched.
    /// </summary>
    public long? MinAgeMs { get; init; }

    /// <summary>
    /// Whether the fetched page is kept in the cache for a later request.
    /// </summary>
    public bool Store { get; init; } = true;

    // Whether the cache alone may answer, and the site hears nothing of the request
    internal bool IsAlone => MinAgeMs is not null;
}
