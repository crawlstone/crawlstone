using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Scrape.Cache;

/// <summary>
/// <see cref="PageCacheOptions"/> as the dashboard edits them.
/// </summary>
public static class PageCacheSection
{
    public static EditableSection Editable { get; } = new(
        PageCacheOptions.Section,
        "Cache",
        [
            new(
                Name: nameof(PageCacheOptions.Enabled),
                Label: "Page cache",
                Help: "Keeps fetched pages, shared by all API keys."),
            new(
                Name: nameof(PageCacheOptions.DefaultMaxAgeHours),
                Label: "Default age",
                Help: "How old a cached page may be when the request doesn't say.")
            {
                Unit = "hours"
            },
            new(
                Name: nameof(PageCacheOptions.MaxAgeDays),
                Label: "Longest age",
                Help: "A request that accepts older pages gets none older than this.")
            {
                Unit = "days"
            },
            new(
                Name: nameof(PageCacheOptions.RetentionDays),
                Label: "Kept for",
                Help: "How long a fetched page is kept.")
            {
                Unit = "days"
            }
        ])
    {
        Description = "Whether a page fetched a while ago may answer a new request for it."
    };
}
