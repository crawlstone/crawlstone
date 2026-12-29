using System.Text.Json;
using Crawlstone.Engine.Infrastructure.Json;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Results;
using Crawlstone.Engine.Map.Requests;

namespace Crawlstone.Engine.Firecrawl.Jobs;

/// <summary>
/// What a crawl was started with, under Firecrawl's names.
/// </summary>
public sealed record CompatCrawlOptions
{
    private const double Second = 1_000;

    /// <summary>
    /// The most pages the crawl takes.
    /// </summary>
    public required int Limit { get; init; }

    /// <summary>
    /// How many links away from the start address a page may be, <c>null</c> for no bound.
    /// </summary>
    public int? MaxDiscoveryDepth { get; init; }

    /// <summary>
    /// Regular expressions of which a page has to match one, empty for all pages.
    /// </summary>
    public required IReadOnlyList<string> IncludePaths { get; init; }

    /// <summary>
    /// Regular expressions of which a page must match none.
    /// </summary>
    public required IReadOnlyList<string> ExcludePaths { get; init; }

    /// <summary>
    /// Whether the expressions match the whole address, not only the path.
    /// </summary>
    public required bool RegexOnFullURL { get; init; }

    /// <summary>
    /// How the sitemaps are used.
    /// </summary>
    public required SitemapMode Sitemap { get; init; }

    /// <summary>
    /// Whether addresses that differ only in their query are one page.
    /// </summary>
    public required bool IgnoreQueryParameters { get; init; }

    /// <summary>
    /// Whether links that are not below the start address are followed too.
    /// </summary>
    public required bool CrawlEntireDomain { get; init; }

    /// <summary>
    /// Whether subdomains are crawled too.
    /// </summary>
    public required bool AllowSubdomains { get; init; }

    /// <summary>
    /// Whether links to other sites are followed.
    /// </summary>
    public required bool AllowExternalLinks { get; init; }

    /// <summary>
    /// The pause between pages in seconds, <c>null</c> for none asked.
    /// </summary>
    public double? Delay { get; init; }

    /// <summary>
    /// How many pages of the crawl run at once, <c>null</c> for the configured default.
    /// </summary>
    public int? MaxConcurrency { get; init; }

    /// <summary>
    /// How each page is scraped.
    /// </summary>
    public required CompatCrawlScrapeOptions ScrapeOptions { get; init; }

    internal static CompatCrawlOptions Of(OpenJob crawl) => Of(crawl.Request);

    // Of a request as a job may show it
    internal static CompatCrawlOptions Of(JsonElement request) =>
        Of(request.Deserialize<CrawlRequest>(CrawlstoneJson.Options)!);

    internal static CompatCrawlOptions Of(CrawlRequest request) =>
        new()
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
