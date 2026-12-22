using System.Collections.Concurrent;

namespace Flint.Features.Fetching.Http;

/// <summary>
/// Knows which proxies ask for their password. Where a proxy carries a request, a 407 can be the site's as well, so
/// only the proxy itself is believed, asked for a page that no site can answer for.
/// </summary>
internal sealed class ProxyLogins(EgressNetwork network, NetworkClock clock)
{
    // Asking again costs an idle proxy two requests more
    private static readonly TimeSpan Memory = TimeSpan.FromMinutes(10);

    private const int MostProxies = 10_000;

    private readonly ConcurrentDictionary<Uri, long> _asked = new();

    /// <summary>Whether the visit's proxy asked for the password it is stored with a while ago.</summary>
    public bool HasAsked(HttpVisit visit) =>
        CarrierOf(visit) is { } proxy
        && _asked.TryGetValue(proxy.Address, out var at)
        && clock.Since(at) < Memory;

    /// <summary>Whether the answer to a visit without the password is its proxy asking for it.</summary>
    public async Task<bool> IsAskedForAsync(HttpVisit visit, HttpAnswer answer, CancellationToken cancellationToken)
    {
        if (answer.StatusCode is not 407 || CarrierOf(visit) is not { } proxy) return false;
        if (!await network.AsksForPasswordAsync(proxy, cancellationToken)) return false;

        if (_asked.Count >= MostProxies) _asked.Clear();

        _asked[proxy.Address] = clock.Now;

        return true;
    }

    private static EgressProxy? CarrierOf(HttpVisit visit) =>
        visit.Egress.Proxy is { Credentials: not null } proxy && proxy.Carries(visit.Url)
            ? proxy
            : null;
}
