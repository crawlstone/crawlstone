using System.Collections.Concurrent;
using Crawlstone.Engine.Proxies.Checks;
using Crawlstone.Engine.Proxies.Health;
using Crawlstone.Engine.Proxies.Options;
using Crawlstone.Engine.Proxies.Selection;
using Crawlstone.Engine.Proxies.ValueObjects;
using Marten;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Proxies;

/// <summary>
/// Gives pages their proxies and learns from what became of them.
/// </summary>
public sealed class ProxyPool(
    ProxyCatalog catalog, ProxySelector selector, ProxyActivity activity, ProxyHealthLog log, ProxyHealthWriter writer,
    ProxyChecks checks, IDocumentStore store, TimeProvider time, IOptionsMonitor<ProxiesOptions> options)
    : IProxyPresence
{
    private static readonly TimeSpan RestAtHost = TimeSpan.FromMinutes(30);

    // Sites a proxy did not reach since it last worked; one site says nothing about the proxy
    private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<string, byte>> _unreached = new();

    /// <summary>
    /// When pages go through a proxy.
    /// </summary>
    public ProxyPolicy Policy => options.CurrentValue.Use;

    /// <inheritdoc />
    public async Task<bool> HasProxiesAsync(CancellationToken cancellationToken)
    {
        if (Policy is ProxyPolicy.Never) return false;

        var proxies = await catalog.ListAsync(cancellationToken);
        return proxies.Any(state => state.Proxy.Enabled);
    }

    /// <summary>
    /// Picks a proxy for the page.
    /// Its user calls <see cref="Enter"/> and <see cref="ReportAsync"/>.
    /// </summary>
    /// <param name="wish">What the page asks of a proxy.</param>
    /// <param name="cancellationToken">Cancels the pick.</param>
    /// <returns>The proxy, or <c>null</c> when none is left or the settings say to use none.</returns>
    public async Task<ProxyEndpoint?> PickAsync(ProxyWish wish, CancellationToken cancellationToken)
    {
        if (Policy is ProxyPolicy.Never) return null;

        var proxies = await catalog.ListAsync(cancellationToken);
        if (!proxies.Any(proxy => proxy.IsAvailable)) return null;

        var refused = await RefusedByAsync(wish.Host, cancellationToken);
        var sticky = TimeSpan.FromMinutes(options.CurrentValue.StickyMinutes);
        var chosen = selector.Choose(proxies, wish, refused, sticky);
        if (chosen is not null) activity.Choose(chosen.Id);

        return chosen;
    }

    /// <summary>
    /// Counts a request through the proxy until the result is disposed.
    /// </summary>
    public IDisposable Enter(Guid id) => activity.Enter(id);

    /// <summary>
    /// Notes what became of a request to the host; never throws.
    /// </summary>
    public async Task ReportAsync(
        Guid id, string host, ProxyOutcome outcome, string? error, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();

        switch (outcome)
        {
            case ProxyOutcome.Worked:
                activity.Stay(host, id);
                _unreached.TryRemove(id, out _);
                log.Add(ProxyHealthChange.Success(id, now));
                break;

            case ProxyOutcome.Blocked:
                activity.Leave(host, id);
                log.Add(ProxyHealthChange.Success(id, now));
                await writer.RestAtHostAsync(ProxyHostRest.Of(id, host, now + RestAtHost), cancellationToken);
                break;

            case ProxyOutcome.SiteUnreachable:
                activity.Leave(host, id);
                NoteUnreached(id, host);
                break;

            case ProxyOutcome.Suspect:
                activity.Leave(host, id);
                checks.Suspect(id);
                break;

            default:
                activity.Leave(host, id);
                var isWrongPassword = outcome is ProxyOutcome.WrongPassword;
                var text = isWrongPassword ? ProxyHealth.WrongPassword : error ?? "Can't be reached";
                log.Add(ProxyHealthChange.Failure(id, now, text, isWrongPassword));
                await writer.FlushAsync(cancellationToken);

                // One that only seemed dead passes, which takes the failure back
                if (!isWrongPassword) checks.Suspect(id);
                break;
        }
    }

    // The test tells a proxy that reaches nothing any more from sites that are down
    private void NoteUnreached(Guid id, string host)
    {
        var hosts = _unreached.GetOrAdd(id, _ => new ConcurrentDictionary<string, byte>());
        hosts[host] = 0;
        if (hosts.Count < options.CurrentValue.FailuresToRest) return;

        if (_unreached.TryRemove(id, out _)) checks.Suspect(id);
    }

    private async Task<IReadOnlySet<Guid>> RefusedByAsync(string host, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        await using var session = store.QuerySession();
        var refused = await session
            .Query<ProxyHostRest>()
            .Where(rest => rest.Host == host && rest.Until > now)
            .Select(rest => rest.ProxyId)
            .ToListAsync(cancellationToken);

        return refused.ToHashSet();
    }
}
