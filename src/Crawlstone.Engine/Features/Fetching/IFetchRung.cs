namespace Crawlstone.Engine.Features.Fetching;

/// <summary>One way to get a page. It throws a `CrawlstoneException` when it brings none back.</summary>
internal interface IFetchRung
{
    Task<FetchedPage> FetchAsync(FetchRequest request, Egress egress, CancellationToken cancellationToken);
}
