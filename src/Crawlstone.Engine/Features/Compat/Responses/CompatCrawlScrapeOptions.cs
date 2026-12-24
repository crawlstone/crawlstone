using Crawlstone.Engine.Features.Scraping;

namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>What tells two crawls apart; headers and actions, which can be secrets, are not among it.</summary>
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
