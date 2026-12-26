using Crawlstone.Engine.Scrape.Requests;

namespace Crawlstone.Engine.Scrape.Cache;

/// <summary>
/// Settings of the page cache.
/// </summary>
public sealed class PageCacheOptions
{
    public const string Section = "Cache";

    /// <summary>
    /// Whether fetched pages are kept and may answer a later request.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// How old a cached page may be when the request names no age, in hours.
    /// </summary>
    public int DefaultMaxAgeHours { get; set; } = 48;

    /// <summary>
    /// How old a cached page may be for any request, in days.
    /// </summary>
    public int MaxAgeDays { get; set; } = 7;

    /// <summary>
    /// How long a fetched page is kept, in days.
    /// </summary>
    public int RetentionDays { get; set; } = 7;

    /// <summary>
    /// Whether a fetched page is kept for whoever asks next.
    /// </summary>
    public bool Stores(ScrapeRequest request) => Enabled && request.Cache.Store;
}
