using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Proxies;
using Crawlstone.Engine.Proxies.Options;
using Crawlstone.Engine.Proxies.Selection;

namespace Crawlstone.Engine.Fetch.Outbound;

// The proxies of the pool, as a connection needs them
internal sealed class PooledProxies(ProxyPool pool, ProxyConnections connections) : IEgressProxies
{
    public ProxyUse UseFor(ProxyUse asked) =>
        asked is ProxyUse.Auto && pool.Policy is ProxyPolicy.Always
            ? ProxyUse.Always
            : asked;

    public async Task<EgressProxy?> PickAsync(
        FetchRequest request, IReadOnlyList<EgressProxy> tried, CancellationToken cancellationToken)
    {
        var excluded = tried.Select(proxy => proxy.Id).ToHashSet();
        var wish = new ProxyWish(HostOf(request.Url), request.Country, excluded);
        var chosen = await pool.PickAsync(wish, cancellationToken);

        return chosen is null
            ? null
            : connections.To(chosen);
    }

    public IDisposable Enter(EgressProxy proxy) => pool.Enter(proxy.Id);

    public Task ReportAsync(
        EgressProxy proxy, Uri url, ProxyOutcome outcome, string? error, CancellationToken cancellationToken) =>
        pool.ReportAsync(proxy.Id, HostOf(url), outcome, error, cancellationToken);

    private static string HostOf(Uri url) => url.IdnHost.ToLowerInvariant();
}
