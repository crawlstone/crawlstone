using Crawlstone.Engine.Proxies.ValueObjects;

namespace Crawlstone.Engine.Proxies.Selection;

// Among equal proxies: the one with the fewest running requests, then the one chosen longest ago
/// <summary>
/// Chooses the proxy of a page: the one its site had last, otherwise preferably one of the wished country.
/// </summary>
public sealed class ProxySelector(ProxyActivity activity)
{
    /// <summary>
    /// Chooses a proxy among the available ones.
    /// </summary>
    /// <param name="proxies">Every proxy with its health.</param>
    /// <param name="wish">What the page asks of a proxy.</param>
    /// <param name="refused">The proxies the site turned away.</param>
    /// <param name="sticky">How long a site stays with its proxy.</param>
    /// <returns>The chosen proxy, or <c>null</c> when none is left.</returns>
    public ProxyEndpoint? Choose(
        IReadOnlyList<ProxyState> proxies, ProxyWish wish, IReadOnlySet<Guid> refused, TimeSpan sticky)
    {
        var available = proxies
            .Where(state => state.IsAvailable && !refused.Contains(state.Proxy.Id))
            .Where(state => !wish.Excluded.Contains(state.Proxy.Id))
            .ToList();

        var last = activity.StickyOf(wish.Host, sticky);
        var stays = available.FirstOrDefault(state => state.Proxy.Id == last);
        if (stays is not null) return stays.Proxy;

        return available
            .OrderByDescending(state => IsIn(state.Proxy, wish.Country))
            .ThenBy(state => activity.RunningOf(state.Proxy.Id))
            .ThenBy(state => activity.TurnOf(state.Proxy.Id))
            .ThenBy(state => state.Health?.LastUsedAt ?? DateTimeOffset.MinValue)
            .FirstOrDefault()
            ?.Proxy;
    }

    private static bool IsIn(ProxyEndpoint proxy, string? country) =>
        proxy.Country is not null && string.Equals(proxy.Country, country, StringComparison.OrdinalIgnoreCase);
}
