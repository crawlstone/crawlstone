namespace Crawlstone.Engine.Features.Compat.Requests;

// The body of POST `/v2/scrape`
internal sealed record CompatScrapeRequest : CompatScrapeOptions
{
    public string? Url { get; init; }
}
