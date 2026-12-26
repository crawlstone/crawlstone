namespace Crawlstone.Engine.Features.Mapping;

/// <summary>
/// How a map or a crawl uses the sitemaps.
/// </summary>
public enum SitemapMode
{
    /// <summary>
    /// The sitemaps as well as the other sources: the links of pages and, for a map, lately scraped pages.
    /// </summary>
    Include,
    /// <summary>
    /// The other sources alone, no sitemap.
    /// </summary>
    Skip,
    /// <summary>
    /// The sitemaps alone; links and lately scraped pages don't count.
    /// </summary>
    Only
}
