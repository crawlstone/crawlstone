using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Map.Requests;

namespace Crawlstone.Engine.Map.Discovery;

// One map under way: what is asked for, by whom, and until when
internal sealed record MapRun(
    MapRequest Request,
    Caller Caller,
    Deadline Deadline,
    AddressShare Share,
    ProxyTraffic Traffic
)
{
    // One more than asked for tells that there are more. A search has to see them all before it can put them in order
    public int MostPages => (Request.Search is null ? Request.Limit : MapRequestRules.MaxLimit) + 1;
}
