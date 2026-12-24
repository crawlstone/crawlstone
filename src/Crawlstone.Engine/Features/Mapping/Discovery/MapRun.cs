using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Mapping.Discovery;

/// <summary>One map under way: what is asked for, by whom, and until when.</summary>
internal sealed record MapRun(
    MapRequest Request,
    Caller Caller,
    Deadline Deadline,
    AddressShare Share
)
{
    // One more than asked for tells that there are more. A search has to see them all before it can put them in order
    public int MostPages => (Request.Search is null ? Request.Limit : MapRequestRules.MaxLimit) + 1;
}
