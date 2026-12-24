namespace Crawlstone.Engine.Features.Compat.Requests;

/// <summary>The body of POST `/v2/scrape`.</summary>
internal sealed record CompatScrapeRequest : CompatScrapeOptions
{
    public string? Url { get; init; }
}
