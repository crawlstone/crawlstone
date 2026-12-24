using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Scraping;

/// <summary>One page to scrape, as both APIs hand it to the scraper; only the URL has no default.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ScrapeRequest : ScrapeOptions
{
    public required Uri Url { get; init; }
}
