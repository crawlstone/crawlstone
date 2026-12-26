namespace Crawlstone.Engine.Features.Fetching;

/// <summary>
/// Fetches pages from sites.
/// </summary>
public interface IPageFetcher
{
    /// <summary>
    /// Fetches one page within the request's timeout.
    /// Throws a <c>CrawlstoneException</c> when it gets no page.
    /// </summary>
    Task<FetchOutcome> FetchAsync(FetchRequest request, CancellationToken cancellationToken);
}
