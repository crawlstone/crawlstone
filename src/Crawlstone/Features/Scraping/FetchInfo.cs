using System.Text.Json.Serialization;
using Crawlstone.Features.Fetching;
using Crawlstone.Infrastructure.Json;

namespace Crawlstone.Features.Scraping;

/// <summary>How the page was got.</summary>
public sealed record FetchInfo(
    FetchRung Rung,
    CacheStatus Cache,
    DateTimeOffset? CachedAt,
    [property: JsonPropertyName("durationMs"), JsonConverter(typeof(MillisecondsConverter))] TimeSpan Duration,
    IReadOnlyList<FetchAttempt> Attempts);
