using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;

namespace Crawlstone.Engine.Fetch;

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
