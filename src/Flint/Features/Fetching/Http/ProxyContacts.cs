using System.Collections.Concurrent;
using Flint.Features.Proxies;
using Flint.Infrastructure.Errors;
using Microsoft.Extensions.Options;

namespace Flint.Features.Fetching.Http;

/// <summary>
/// Remembers which proxies worked a moment ago. One that refuses a connection or its password after that, or breaks a
/// connection off, may have as many of them as it takes, or a rule against the site, and a site can bring both about:
/// it is only suspected. Some close the connection for every site that is down, so one that breaks off stays suspected
/// for as long as there is a test page to settle it.
/// </summary>
internal sealed class ProxyContacts(NetworkClock clock, IOptionsMonitor<ProxiesOptions> proxies)
{
    // As long as a connection made for one page may be kept for the next
    private static readonly TimeSpan Memory = TimeSpan.FromMinutes(2);

    private const int MostProxies = 10_000;

    private readonly ConcurrentDictionary<(Uri Address, int Login, bool IsLetIn), long> _last = new();

    /// <summary>The proxy took a connection, or with `isLetIn` a request, its password included.</summary>
    public void Note(EgressProxy proxy, bool isLetIn)
    {
        if (_last.Count >= MostProxies) _last.Clear();

        _last[KeyOf(proxy, isLetIn)] = clock.Now;
    }

    /// <summary>The failure as a mere suspicion or as the proxy's own, by how far it came a moment ago.</summary>
    public FlintException Judge(EgressProxy proxy, bool isLetIn, FlintException failure)
    {
        var isRecent = _last.TryGetValue(KeyOf(proxy, isLetIn), out var at) && clock.Since(at) < Memory;
        if (isRecent && NetworkFailures.IsOfProxy(failure)) return HttpTunnel.Suspect(failure.Error.Message, failure);

        // Nothing else would ever find out that it is dead
        var isFinal = !isRecent && proxies.CurrentValue.FindTestPage() is null;

        return isFinal && NetworkFailures.FaultOf(failure) is ProxyFault.Suspect
            ? HttpTunnel.Broken(failure)
            : failure;
    }

    // The hash, since the proxy itself would keep its password in memory
    private static (Uri Address, int Login, bool IsLetIn) KeyOf(EgressProxy proxy, bool isLetIn) =>
        (proxy.Address, proxy.GetHashCode(), isLetIn);
}
