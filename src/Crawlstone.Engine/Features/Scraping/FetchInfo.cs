using System.Text.Json.Serialization;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Infrastructure.Json;

namespace Crawlstone.Engine.Features.Scraping;

/// <summary>How the page was got.</summary>
public sealed record FetchInfo(
    FetchRung Rung,
    CacheStatus Cache,
    DateTimeOffset? CachedAt,
    [property: JsonPropertyName("durationMs"), JsonConverter(typeof(MillisecondsConverter))] TimeSpan Duration,
    IReadOnlyList<FetchAttempt> Attempts);
