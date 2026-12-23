using System.Text.Json.Serialization;
using Crawlstone.Features.Mapping;
using Crawlstone.Features.Scraping;

namespace Crawlstone.Features.Jobs;

/// <summary>A crawl from one start address.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CrawlRequest
{
    public required Uri Url { get; init; }

    public int Limit { get; init; } = 1_000;

    public int? MaxDepth { get; init; }

    public IReadOnlyList<string> IncludePaths { get; init; } = [];

    public IReadOnlyList<string> ExcludePaths { get; init; } = [];

    public bool MatchFullUrl { get; init; }

    public SitemapMode Sitemap { get; init; }

    public bool EntireDomain { get; init; }

    public bool Subdomains { get; init; }

    public bool ExternalLinks { get; init; }

    public bool IgnoreQueryParameters { get; init; } = true;

    public int? DelayMs { get; init; }

    public int? Concurrency { get; init; }

    public ScrapeOptions Scrape { get; init; } = new();

    public JobWebhook? Webhook { get; init; }
}
