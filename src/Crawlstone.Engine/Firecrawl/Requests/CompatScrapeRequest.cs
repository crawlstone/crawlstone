namespace Crawlstone.Engine.Firecrawl.Requests;

// The body of POST `/v2/scrape`
internal sealed record CompatScrapeRequest : CompatScrapeOptions
{
    public string? Url { get; init; }
}
