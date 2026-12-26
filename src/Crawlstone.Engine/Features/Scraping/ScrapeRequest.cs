using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Scraping;

/// <summary>
/// One page to scrape; only the URL has no default.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ScrapeRequest : ScrapeOptions
{
    /// <summary>
    /// The address of the page.
    /// </summary>
    public required Uri Url { get; init; }
}
