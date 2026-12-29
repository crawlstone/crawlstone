namespace Crawlstone.Engine.Jobs.Crawls;

/// <summary>
/// What a page brought its crawl beside the result.
/// </summary>
public sealed record CrawlFindings
{
    /// <summary>
    /// The most pages the crawl may have.
    /// </summary>
    public required int Limit { get; init; }

    /// <summary>
    /// The found addresses, each once, in the order to visit them.
    /// </summary>
    public IReadOnlyList<FoundPage> Pages { get; init; } = [];

    /// <summary>
    /// The homepages of other sites it links to, each once, which the crawl leaves out but tells of.
    /// </summary>
    public IReadOnlyList<FoundPage> ExternalHomepages { get; init; } = [];

    /// <summary>
    /// Whether the crawl limits the depth, so that a page found on a shorter way must get the lower one.
    /// </summary>
    public bool IsDepthLimited { get; init; }

    /// <summary>
    /// The key of the address the page led to when it is another one than its own, otherwise <c>null</c>.
    /// </summary>
    public string? FinalKey { get; init; }

    /// <summary>
    /// The address the start of the crawl led to, <c>null</c> for any other page.
    /// </summary>
    public Uri? LandedAt { get; init; }

    /// <summary>
    /// Why the crawl cannot go on at all, <c>null</c> when it can.
    /// </summary>
    public string? Failure { get; init; }
}
