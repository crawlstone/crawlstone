namespace Crawlstone.Engine.Features.Fetching;

public interface IPageFetcher
{
    /// <summary>
    /// Fetches one page within the request's timeout; without any page it throws a `CrawlstoneException`.
    /// </summary>
    Task<FetchOutcome> FetchAsync(FetchRequest request, CancellationToken cancellationToken);
}
