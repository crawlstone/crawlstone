using System.Text.Json;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Mapping;
using Crawlstone.Engine.Infrastructure.Json;

namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>What a crawl was started with, under Firecrawl's names.</summary>
public sealed record CompatCrawlOptions
{
    private const double Second = 1_000;

    public required int Limit { get; init; }

    public int? MaxDiscoveryDepth { get; init; }

    public required IReadOnlyList<string> IncludePaths { get; init; }

    public required IReadOnlyList<string> ExcludePaths { get; init; }

    public required bool RegexOnFullURL { get; init; }

    public required SitemapMode Sitemap { get; init; }

    public required bool IgnoreQueryParameters { get; init; }

    public required bool CrawlEntireDomain { get; init; }

    public required bool AllowSubdomains { get; init; }

    public required bool AllowExternalLinks { get; init; }

    public double? Delay { get; init; }

    public int? MaxConcurrency { get; init; }

    public required CompatCrawlScrapeOptions ScrapeOptions { get; init; }

    internal static CompatCrawlOptions Of(OpenJob crawl)
    {
        var request = crawl.Request.Deserialize<CrawlRequest>(CrawlstoneJson.Options)!;

        return new CompatCrawlOptions
        {
            Limit = request.Limit,
            MaxDiscoveryDepth = request.MaxDepth,
            IncludePaths = request.IncludePaths,
            ExcludePaths = request.ExcludePaths,
            RegexOnFullURL = request.MatchFullUrl,
            Sitemap = request.Sitemap,
            IgnoreQueryParameters = request.IgnoreQueryParameters,
            CrawlEntireDomain = request.EntireDomain,
            AllowSubdomains = request.Subdomains,
            AllowExternalLinks = request.ExternalLinks,
            Delay = request.DelayMs / Second,
            MaxConcurrency = request.Concurrency,
            ScrapeOptions = CompatCrawlScrapeOptions.Of(request.Scrape)
        };
    }
}
