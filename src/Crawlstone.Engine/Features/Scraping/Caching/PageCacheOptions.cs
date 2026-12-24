using System.ComponentModel.DataAnnotations;
using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Scraping.Caching;

[RuntimeSettings("Cache", Order = 130)]
public sealed class PageCacheOptions
{
    [Setting("Page cache", "Whether a page fetched a while ago may answer a new request for it.")]
    public bool Enabled { get; set; } = true;

    [Setting("Default age", "How old a cached page may be when the request doesn't say.", Unit = "hours")]
    [Range(0, 8_760)]
    public int DefaultMaxAgeHours { get; set; } = 48;

    [Setting("Longest age", "A request that accepts older pages gets none older than this.", Unit = "days")]
    [Range(1, 365)]
    public int MaxAgeDays { get; set; } = 7;

    [Setting("Kept for", "How long a fetched page is kept.", Unit = "days"), Range(1, 365)]
    public int RetentionDays { get; set; } = 7;

    /// <summary>Whether a fetched page is kept for whoever asks next.</summary>
    public bool Stores(ScrapeRequest request) => Enabled && request.Cache.Store;
}
