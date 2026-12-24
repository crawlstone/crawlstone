using System.Collections.Concurrent;
using Crawlstone.Engine.Features.Proxies.Checking;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Fetching.Http;

/// <summary>
/// Remembers which proxies worked a moment ago. One that refuses a connection or its password after that, or breaks a
/// connection off, may have as many of them as it takes, or a rule against the site, and a site can bring both about:
/// it is only suspected. Some close the connection for every site that is down, so one that breaks off stays suspected
/// for as long as its test can settle it.
/// </summary>
internal sealed class ProxyContacts(NetworkClock clock, ProxyTestability testability)
{
    // As long as a connection made for one page may be kept for the next
    private static readonly TimeSpan Memory = TimeSpan.FromMinutes(2);

    private const int MostProxies = 10_000;

    private readonly ConcurrentDictionary<(Uri Address, Guid Id, bool IsLetIn), long> _last = new();

    /// <summary>The proxy took a connection, or with `isLetIn` a request, its password included.</summary>
    public void Note(EgressProxy proxy, bool isLetIn)
    {
        if (_last.Count >= MostProxies) _last.Clear();

        _last[KeyOf(proxy, isLetIn)] = clock.Now;
    }

    /// <summary>The failure as a mere suspicion or as the proxy's own, by how far it came a moment ago.</summary>
    public CrawlstoneException Judge(EgressProxy proxy, bool isLetIn, CrawlstoneException failure)
    {
        var isRecent = _last.TryGetValue(KeyOf(proxy, isLetIn), out var at) && clock.Since(at) < Memory;
        if (isRecent && NetworkFailures.IsOfProxy(failure)) return HttpTunnel.Suspect(failure.Error.Message, failure);

        // Nothing else would ever find out that it is dead
        var isFinal = !isRecent && !testability.CanTell(proxy.Id);

        return isFinal && NetworkFailures.FaultOf(failure) is ProxyFault.Suspect
            ? HttpTunnel.Broken(failure)
            : failure;
    }

    // Without the login, since a proxy is asked with it and without
    private static (Uri Address, Guid Id, bool IsLetIn) KeyOf(EgressProxy proxy, bool isLetIn) =>
        (proxy.Address, proxy.Id, isLetIn);
}
