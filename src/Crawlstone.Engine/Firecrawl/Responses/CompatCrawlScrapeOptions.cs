using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Engine.Scrape.Requests;

namespace Crawlstone.Engine.Firecrawl.Responses;

/// <summary>
/// The scrape options of a crawl that tell two crawls apart.
/// Headers and actions, which can be secrets, are not among them.
/// </summary>
/// <param name="Formats">What is returned of each page.</param>
/// <param name="OnlyMainContent">Whether only the main content of a page is kept.</param>
/// <param name="IncludeTags">CSS selectors of what is kept of a page, empty when none were chosen.</param>
/// <param name="ExcludeTags">CSS selectors of what is left out of a page.</param>
/// <param name="Timeout">The time a page may take, in milliseconds.</param>
public sealed record CompatCrawlScrapeOptions(
    IReadOnlyList<FormatRequest> Formats,
    bool OnlyMainContent,
    IReadOnlyList<string> IncludeTags,
    IReadOnlyList<string> ExcludeTags,
    int Timeout
)
{
    internal static CompatCrawlScrapeOptions Of(ScrapeOptions options) =>
        new(
            Formats: options.Formats,
            OnlyMainContent: options.Content.MainOnly,
            IncludeTags: options.Content.Include,
            ExcludeTags: options.Content.Exclude,
            Timeout: options.Request.TimeoutMs
        );
}
