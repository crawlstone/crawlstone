using System.Collections.Concurrent;
using Crawlstone.Engine.Fetch.Outbound;

namespace Crawlstone.Engine.Fetch.Http;

// What a handler's connections moved through its proxy, by site: requests share them, so none can count its own bytes
internal sealed class SiteTraffic(EgressProxy? proxy)
{
    private const int MostSites = 10_000;

    private readonly ConcurrentDictionary<string, ProxyTraffic> _sites = new();

    // What connections for the URL add to. Those to a proxy that takes the request itself serve all sites
    public ProxyTraffic Of(Uri url)
    {
        // Loses what open connections still move, which is little and rare
        if (_sites.Count >= MostSites) _sites.Clear();

        return _sites.GetOrAdd(KeyOf(url), _ => new ProxyTraffic());
    }

    // What came together since the last request for the URL; two at once can get each other's share
    public long Take(Uri url) => _sites.TryGetValue(KeyOf(url), out var traffic) ? traffic.Take() : 0;

    private string KeyOf(Uri url) => proxy is not null && proxy.Carries(url) ? "" : Origins.Of(url);
}
