namespace Crawlstone.Engine.Features.Proxies.Selection;

/// <summary>
/// Chooses the proxy of a page (docs/plan/20-fetch-engine.md §8): the one its site had last, otherwise one of the
/// country, with the least to do, chosen longest ago.
/// </summary>
public sealed class ProxySelector(ProxyActivity activity)
{
    /// <summary>Null when none is left. `refused` are the proxies the site turned away.</summary>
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
