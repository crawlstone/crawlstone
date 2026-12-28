using System.Text.Json.Serialization;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Infrastructure.Json;
using Crawlstone.Engine.Scrape.Cache;

namespace Crawlstone.Engine.Scrape.Results;

/// <summary>
/// How the page was got.
/// </summary>
/// <param name="Rung">The way that brought the page: plain HTTP or a browser, with or without a proxy.</param>
/// <param name="Cache">Whether the page came from the cache.</param>
/// <param name="CachedAt">When the cached page was fetched, <c>null</c> for a page fetched now.</param>
/// <param name="Duration">How long it took to get the page, without reading it, as <c>durationMs</c> in JSON.</param>
/// <param name="Attempts">The tries to fetch the page, in their order.</param>
public sealed record FetchInfo(
    FetchRung Rung,
    CacheStatus Cache,
    DateTimeOffset? CachedAt,
    [property: JsonPropertyName("durationMs"), JsonConverter(typeof(MillisecondsConverter))] TimeSpan Duration,
    IReadOnlyList<FetchAttempt> Attempts);
