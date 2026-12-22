using System.Collections.Concurrent;
using Microsoft.Extensions.Options;

namespace Flint.Features.Proxies.Checking;

/// <summary>
/// Knows whose test can tell a dead proxy from a dead site: there is a test page, and it did not stay away from the
/// last test of the proxy even without it.
/// </summary>
public sealed class ProxyTestability(IOptionsMonitor<ProxiesOptions> options)
{
    private readonly ConcurrentDictionary<Guid, Uri> _missing = new();

    public bool CanTell(Guid id) =>
        options.CurrentValue.FindTestPage() is { } page && _missing.GetValueOrDefault(id) != page;

    public void Note(Guid id, Uri page, ProxyTestOutcome outcome)
    {
        if (outcome is ProxyTestOutcome.Unknown)
            _missing[id] = page;
        else
            _missing.TryRemove(id, out _);
    }
}
