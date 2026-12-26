namespace Crawlstone.Engine.Features.Fetching;

// One way to get a page; throws CrawlstoneException when it brings none
internal interface IFetchRung
{
    Task<FetchedPage> FetchAsync(FetchRequest request, Egress egress, CancellationToken cancellationToken);
}
