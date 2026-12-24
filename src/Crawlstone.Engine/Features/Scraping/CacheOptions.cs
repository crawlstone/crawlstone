using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Scraping;

/// <summary>How the page cache is used.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CacheOptions
{
    // Null for the setting `Cache:DefaultMaxAgeHours`; 0 fetches in any case
    public long? MaxAgeMs { get; init; }

    // Set, only a cached page at least this old is taken and nothing is fetched
    public long? MinAgeMs { get; init; }

    public bool Store { get; init; } = true;
}
