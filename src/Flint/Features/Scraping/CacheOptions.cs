using System.Text.Json.Serialization;

namespace Flint.Features.Scraping;

/// <summary>How the page cache is used.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CacheOptions
{
    public long MaxAgeMs { get; init; } = 172_800_000;

    public long? MinAgeMs { get; init; }

    public bool Store { get; init; } = true;
}
