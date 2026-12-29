using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;

namespace Crawlstone.Engine.Fetch.Robots;

// How a robots.txt is fetched: the way its page is
internal sealed record RobotsAccess(Egress Egress, bool SkipTls)
{
    // A file several pages wait for counts for the one that asked first
    public ProxyTraffic Traffic { get; init; } = new();

    public static RobotsAccess For(FetchRequest request, Egress egress) =>
        new(egress, request.SkipTls)
        {
            Traffic = request.Traffic
        };
}
