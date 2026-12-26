namespace Crawlstone.Engine.Features.Scraping;

/// <summary>
/// What the page cache did for a scrape.
/// </summary>
public enum CacheStatus
{
    /// <summary>
    /// The page came from the cache.
    /// </summary>
    Hit,
    /// <summary>
    /// The cache was asked and had no fitting page.
    /// </summary>
    Miss,
    /// <summary>
    /// The cache was not asked.
    /// </summary>
    Bypass
}
