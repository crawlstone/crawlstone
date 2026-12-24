using System.Text.Json;
using System.Text.Json.Serialization;
using Crawlstone.Engine.Features.Mapping;

namespace Crawlstone.Engine.Features.Compat.Requests;

/// <summary>The body of POST `/v2/crawl`. What is null was not sent.</summary>
internal sealed record CompatCrawlRequest
{
    public string? Url { get; init; }

    public int? Limit { get; init; }

    public int? MaxDiscoveryDepth { get; init; }

    public IReadOnlyList<string>? IncludePaths { get; init; }

    public IReadOnlyList<string>? ExcludePaths { get; init; }

    public bool? RegexOnFullURL { get; init; }

    public SitemapMode? Sitemap { get; init; }

    public bool? IgnoreQueryParameters { get; init; }

    public bool? CrawlEntireDomain { get; init; }

    public bool? AllowSubdomains { get; init; }

    public bool? AllowExternalLinks { get; init; }

    // Seconds, also half of one
    public double? Delay { get; init; }

    public int? MaxConcurrency { get; init; }

    public JsonElement? ScrapeOptions { get; init; }

    // An address or an object
    public JsonElement? Webhook { get; init; }

    public bool? ZeroDataRetention { get; init; }

    // What Crawlstone has no field for
    [JsonExtensionData]
    public Dictionary<string, JsonElement> Others { get; init; } = [];
}
