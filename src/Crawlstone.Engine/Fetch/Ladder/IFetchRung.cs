using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;

namespace Crawlstone.Engine.Fetch.Ladder;

// One way to get a page; throws CrawlstoneException when it brings none
internal interface IFetchRung
{
    Task<FetchedPage> FetchAsync(FetchRequest request, Egress egress, CancellationToken cancellationToken);
}
