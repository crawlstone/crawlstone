using System.Collections.Concurrent;
using Crawlstone.Engine.Proxies.Checks;
using Crawlstone.Engine.Proxies.Options;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Proxies;

/// <summary>
/// Knows whether the test of a proxy can tell a dead proxy from a dead site.
/// </summary>
public sealed class ProxyTestability(IOptionsMonitor<ProxiesOptions> options, TimeProvider time)
{
    // An unreachable test page is remembered this long only, since it can be back without a test
    private static readonly TimeSpan Memory = TimeSpan.FromMinutes(10);

    private readonly ConcurrentDictionary<Guid, (Uri Page, long At)> _missing = new();

    /// <summary>
    /// Whether there is a test page that was not out of reach at the last test of this proxy.
    /// </summary>
    public bool CanTell(Guid id) =>
        options.CurrentValue.FindTestPage() is { } page && !WasMissing(id, page);

    public void Note(Guid id, Uri page, ProxyTestOutcome outcome)
    {
        if (outcome is ProxyTestOutcome.Unknown)
            _missing[id] = (page, time.GetTimestamp());
        else
            _missing.TryRemove(id, out _);
    }

    private bool WasMissing(Guid id, Uri page) =>
        _missing.TryGetValue(id, out var missing)
        && missing.Page == page
        && time.GetElapsedTime(missing.At) < Memory;
}
