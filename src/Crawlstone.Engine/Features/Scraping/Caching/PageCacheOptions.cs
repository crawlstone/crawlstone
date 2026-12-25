namespace Crawlstone.Engine.Features.Scraping.Caching;

public sealed class PageCacheOptions
{
    public const string Section = "Crawlstone:Cache";

    // Whether a page fetched a while ago may answer a new request for it
    public bool Enabled { get; set; } = true;

    // How old a cached page may be when the request doesn't say, in hours
    public int DefaultMaxAgeHours { get; set; } = 48;

    // A request that accepts older pages gets none older than this, in days
    public int MaxAgeDays { get; set; } = 7;

    // How long a fetched page is kept, in days
    public int RetentionDays { get; set; } = 7;

    /// <summary>Whether a fetched page is kept for whoever asks next.</summary>
    public bool Stores(ScrapeRequest request) => Enabled && request.Cache.Store;
}
