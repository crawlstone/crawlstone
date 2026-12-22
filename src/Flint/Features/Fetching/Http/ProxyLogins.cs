using System.Collections.Concurrent;
using System.Net;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Fetching.Http;

/// <summary>
/// Knows whose a 407 is where a proxy carries the request, since a site can send one as well. Only a clear word of the
/// proxy itself counts: it asks when it answers 407 for a page nobody has, the site does once a tunnel to it opens.
/// </summary>
internal sealed class ProxyLogins(EgressNetwork network, NetworkClock clock)
{
    // Asking again costs an idle proxy two requests more
    private static readonly TimeSpan Memory = TimeSpan.FromMinutes(10);

    // How long that it asked stands in for an answer that does not come
    private static readonly TimeSpan LongestMemory = TimeSpan.FromHours(1);

    // For each step of a question, since whoever waits for a robots.txt gives up after five seconds
    private static readonly TimeSpan QuestionLimit = TimeSpan.FromSeconds(2);

    private const int SecurePort = 443;

    private const int MostProxies = 10_000;

    private readonly ConcurrentDictionary<Uri, long> _asked = new();

    // One question at a time, however many pages wait for its answer
    private readonly ConcurrentDictionary<EgressProxy, Lazy<Task<bool>>> _pending = new();

    /// <summary>Whether the visit's proxy asked for the password it is stored with a while ago.</summary>
    public bool HasAsked(HttpVisit visit) =>
        visit.Carrier is { Credentials: not null } proxy && HasAskedWithin(Memory, proxy);

    /// <summary>
    /// Whether the 407 a carried visit got is its proxy asking for the password, which it has not seen yet unless
    /// `isLoggedIn`; otherwise the site said it. Throws when the proxy refuses the password, and a suspicion when it
    /// does not say whose the 407 is.
    /// </summary>
    public async Task<bool> IsAskedForAsync(
        HttpVisit visit, EgressProxy proxy, bool isLoggedIn, CancellationToken cancellationToken)
    {
        var canLogIn = proxy.Credentials is not null && !isLoggedIn;
        if (canLogIn && HasAskedWithin(Memory, proxy)) return true;

        var asked = canLogIn ? WithoutLogin(proxy) : proxy;
        var asks = await AsksAsync(asked, cancellationToken);
        if (asks && canLogIn) return true;
        if (asks) throw network.RefusalOf(proxy);

        var failure = await FindFailureAsync(asked, visit.Url, cancellationToken);
        if (failure is null) return false;
        if (canLogIn && HasAskedWithin(LongestMemory, proxy)) return true;

        throw Judge(failure, canLogIn);
    }

    // What keeps a tunnel to the site from opening, or null when it opened
    private async Task<FlintException?> FindFailureAsync(
        EgressProxy proxy, Uri url, CancellationToken cancellationToken)
    {
        var egress = Egress.Through(proxy);
        var site = new DnsEndPoint(url.IdnHost, url.Port);
        var failure = await network.FindFailureAsync(site, egress, cancellationToken, QuestionLimit);
        if (failure is null || !NetworkFailures.IsForbidden(failure)) return failure;

        // Many proxies open tunnels to this port alone
        var secureSite = new DnsEndPoint(url.IdnHost, SecurePort);

        return await network.FindFailureAsync(secureSite, egress, cancellationToken, QuestionLimit);
    }

    // One that wants a password for tunnels may take pages without, and hand it to the site if it got it
    private static FlintException Judge(FlintException failure, bool canLogIn)
    {
        var isOfTunnels = canLogIn && NetworkFailures.FaultOf(failure) is ProxyFault.WrongPassword;

        return NetworkFailures.IsLikelyOfProxy(failure) && !isOfTunnels
            ? failure
            : HttpTunnel.Suspect("The proxy does not say whether it or the site asks for a password", failure);
    }

    // On a limit of its own, so that a caller who gives up leaves the others their answer
    private async Task<bool> AsksAsync(EgressProxy proxy, CancellationToken cancellationToken)
    {
        var asked = proxy with
        {
            Id = Guid.Empty
        };

        var pending = _pending.GetOrAdd(asked, _ => new Lazy<Task<bool>>(() => AskAsync(asked)));

        return await pending.Value.WaitAsync(cancellationToken);
    }

    private async Task<bool> AskAsync(EgressProxy proxy)
    {
        try
        {
            var asks = await network.AsksForPasswordAsync(proxy, QuestionLimit, CancellationToken.None);

            // Before the question is over, or a page that comes in between asks it again
            if (asks && proxy.Credentials is null) Remember(proxy);

            return asks;
        }
        finally
        {
            _pending.TryRemove(proxy, out _);
        }
    }

    private bool HasAskedWithin(TimeSpan time, EgressProxy proxy) =>
        _asked.TryGetValue(proxy.Address, out var at) && clock.Since(at) < time;

    private void Remember(EgressProxy proxy)
    {
        if (_asked.Count >= MostProxies) _asked.Clear();

        _asked[proxy.Address] = clock.Now;
    }

    private static EgressProxy WithoutLogin(EgressProxy proxy) =>
        proxy with
        {
            User = null,
            Password = null
        };
}
