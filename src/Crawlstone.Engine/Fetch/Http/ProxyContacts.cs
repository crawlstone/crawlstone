using System.Collections.Concurrent;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Proxies;

namespace Crawlstone.Engine.Fetch.Http;

// A site can make a working proxy refuse or break off, so one that just worked is only suspected until tested
internal sealed class ProxyContacts(NetworkClock clock, ProxyTestability testability)
{
    // As long as a connection made for one page may be kept for the next
    private static readonly TimeSpan Memory = TimeSpan.FromMinutes(2);

    private const int MostProxies = 10_000;

    private readonly ConcurrentDictionary<(Uri Address, Guid Id, bool IsLetIn), long> _last = new();

    // The proxy took a connection, or with `isLetIn` a request, its password included
    public void Note(EgressProxy proxy, bool isLetIn)
    {
        if (_last.Count >= MostProxies) _last.Clear();

        _last[KeyOf(proxy, isLetIn)] = clock.Now;
    }

    // The failure as a mere suspicion or as the proxy's own, by how far it came a moment ago
    public CrawlstoneException Judge(EgressProxy proxy, bool isLetIn, CrawlstoneException failure)
    {
        var isRecent = _last.TryGetValue(KeyOf(proxy, isLetIn), out var at) && clock.Since(at) < Memory;
        if (isRecent && NetworkFailures.IsOfProxy(failure)) return HttpTunnel.Suspect(failure.Error.Message, failure);

        // Some proxies close for any site that is down: only a suspect if a test can tell, or nothing finds it dead
        var isFinal = !isRecent && !testability.CanTell(proxy.Id);

        return isFinal && NetworkFailures.FaultOf(failure) is ProxyFault.Suspect
            ? HttpTunnel.Broken(failure)
            : failure;
    }

    // Without the login, since a proxy is asked with it and without
    private static (Uri Address, Guid Id, bool IsLetIn) KeyOf(EgressProxy proxy, bool isLetIn) =>
        (proxy.Address, proxy.Id, isLetIn);
}
