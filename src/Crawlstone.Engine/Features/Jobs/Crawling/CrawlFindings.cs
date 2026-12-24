namespace Crawlstone.Engine.Features.Jobs.Crawling;

/// <summary>What a page brought its crawl beside the result.</summary>
public sealed record CrawlFindings
{
    // How many pages the crawl may have
    public required int Limit { get; init; }

    // Each once, in the order they are to be visited
    public IReadOnlyList<FoundPage> Pages { get; init; } = [];

    // Whether a page found again on a shorter way must know it
    public bool IsDepthLimited { get; init; }

    // Of the address the page led to, when that is another page's than its own
    public string? FinalKey { get; init; }

    // Where the start of the crawl led to
    public Uri? LandedAt { get; init; }

    // Why the crawl can't go on at all
    public string? Failure { get; init; }
}
