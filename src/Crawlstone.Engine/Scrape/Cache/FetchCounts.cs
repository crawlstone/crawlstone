using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Outbound;

namespace Crawlstone.Engine.Scrape.Cache;

// What a fetch adds to while it runs, and whose it is
internal sealed record FetchCounts(ActionProgress Progress)
{
    // Of a fetch that several requests wait for it counts for the one that started it
    public ProxyTraffic Traffic { get; init; } = new();

    // The key of the caller, empty without one
    public Guid Owner { get; init; }
}
