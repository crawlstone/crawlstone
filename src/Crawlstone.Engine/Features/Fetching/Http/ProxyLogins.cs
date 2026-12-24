using System.Collections.Concurrent;
using System.Net;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Fetching.Http;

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

    // How long a caller waits for each answer, since whoever waits for a robots.txt gives up after five seconds
    public static readonly TimeSpan QuestionLimit = TimeSpan.FromSeconds(2);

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

        // Begins before the question, so that it covers all of it
        using var patience = new CancellationTokenSource(QuestionLimit, clock.Provider);
        var asked = canLogIn ? WithoutLogin(proxy) : proxy;
        var question = QuestionTo(asked);
        await WaitAsync(question, patience.Token, cancellationToken);

        var failure = await FindFailureUnlessYesAsync(question, asked, visit.Url, cancellationToken);
        if (HasYes(question)) return canLogIn ? true : throw network.RefusalOf(proxy);
        if (failure is null) return false;
        if (canLogIn && HasAskedWithin(LongestMemory, proxy)) return true;

        throw Judge(failure, canLogIn);
    }

    // A yes that comes while the tunnel is tried ends that: nothing the tunnel could tell would count any more
    private async Task<CrawlstoneException?> FindFailureUnlessYesAsync(
        Task<bool> question, EgressProxy proxy, Uri url, CancellationToken cancellationToken)
    {
        if (HasYes(question)) return null;

        using var answered = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var finding = FindFailureAsync(proxy, url, answered.Token);
        await Task.WhenAny(question, finding);
        if (!HasYes(question)) return await finding;

        await answered.CancelAsync();
        await ((Task)finding).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        return null;
    }

    // What keeps a tunnel to the site from opening, or null when it opened
    private async Task<CrawlstoneException?> FindFailureAsync(
        EgressProxy proxy, Uri url, CancellationToken cancellationToken)
    {
        var egress = Egress.Through(proxy);
        var site = new DnsEndPoint(url.IdnHost, url.Port);
        var failure = await network.FindFailureAsync(site, egress, cancellationToken, QuestionLimit);

        return failure is not null && NetworkFailures.IsForbidden(failure)
            ? await network.FindSecureFailureAsync(url.IdnHost, egress, QuestionLimit, cancellationToken)
            : failure;
    }

    // One that wants a password for tunnels may take pages without, and hand it to the site if it got it
    private static CrawlstoneException Judge(CrawlstoneException failure, bool canLogIn)
    {
        var isOfTunnels = canLogIn && NetworkFailures.FaultOf(failure) is ProxyFault.WrongPassword;

        return NetworkFailures.IsLikelyOfProxy(failure) && !isOfTunnels
            ? failure
            : HttpTunnel.Suspect("The proxy does not say whether it or the site asks for a password", failure);
    }

    private static bool HasYes(Task<bool> question) => question is { IsCompletedSuccessfully: true, Result: true };

    private static async Task WaitAsync(
        Task<bool> question, CancellationToken patience, CancellationToken cancellationToken)
    {
        using var either = CancellationTokenSource.CreateLinkedTokenSource(patience, cancellationToken);

        try
        {
            await question.WaitAsync(either.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // The question goes on for whoever comes next
        }
    }

    // On a limit of its own, so that a slow proxy is heard although its callers gave up
    private Task<bool> QuestionTo(EgressProxy proxy)
    {
        var asked = proxy with
        {
            Id = Guid.Empty
        };

        return _pending.GetOrAdd(asked, _ => new Lazy<Task<bool>>(() => AskAsync(asked))).Value;
    }

    private async Task<bool> AskAsync(EgressProxy proxy)
    {
        try
        {
            var asks = await network.AsksForPasswordAsync(proxy, CancellationToken.None);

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
