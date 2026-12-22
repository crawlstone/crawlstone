using System.Collections.Concurrent;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Fetching.Http;

/// <summary>
/// Remembers which proxies worked a moment ago. One that refuses a connection or its password after that may have as
/// many connections as it takes, or a rule against the site, and a site can bring both about: it is only suspected.
/// </summary>
internal sealed class ProxyContacts(NetworkClock clock)
{
    // As long as a connection made for one page may be kept for the next
    private static readonly TimeSpan Memory = TimeSpan.FromMinutes(2);

    private const int MostProxies = 10_000;

    private readonly ConcurrentDictionary<(Uri Address, int Login, bool IsLetIn), long> _last = new();

    /// <summary>The proxy took a connection, or with `isLetIn` opened a tunnel, its password included.</summary>
    public void Note(EgressProxy proxy, bool isLetIn)
    {
        if (_last.Count >= MostProxies) _last.Clear();

        _last[KeyOf(proxy, isLetIn)] = clock.Now;
    }

    /// <summary>The failure itself, or a mere suspicion when the proxy came as far a moment ago.</summary>
    public FlintException Judge(EgressProxy proxy, bool isLetIn, FlintException failure)
    {
        var isRecent = _last.TryGetValue(KeyOf(proxy, isLetIn), out var at) && clock.Since(at) < Memory;

        return isRecent && NetworkFailures.IsOfProxy(failure)
            ? HttpTunnel.Suspect(failure.Error.Message, failure)
            : failure;
    }

    // The hash, since the proxy itself would keep its password in memory
    private static (Uri Address, int Login, bool IsLetIn) KeyOf(EgressProxy proxy, bool isLetIn) =>
        (proxy.Address, proxy.GetHashCode(), isLetIn);
}
