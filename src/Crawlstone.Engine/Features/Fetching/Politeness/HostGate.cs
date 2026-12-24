using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Features.Fetching.Politeness;

/// <summary>
/// Limits how many fetches run at a host and how close they start, first come first served. Never enter it while
/// holding a slot: two fetches that redirect to each other's host would wait forever.
/// </summary>
internal sealed class HostGate : IDisposable
{
    private static readonly TimeSpan IdleLimit = TimeSpan.FromMinutes(10);

    private static readonly TimeSpan SweepInterval = TimeSpan.FromMinutes(1);

    private static readonly TimeSpan LongestClosing = TimeSpan.FromSeconds(60);

    private readonly Lock _lock = new();

    private readonly Dictionary<string, HostLine> _lines = new(StringComparer.OrdinalIgnoreCase);

    private readonly NetworkClock _clock;

    private readonly IOptionsMonitor<FetchingOptions> _options;

    private readonly ITimer _sweep;

    public HostGate(NetworkClock clock, IOptionsMonitor<FetchingOptions> options)
    {
        _clock = clock;
        _options = options;
        _sweep = clock.Provider.CreateTimer(_ => RemoveIdleLines(), null, SweepInterval, SweepInterval);
    }

    public int KnownHosts
    {
        get
        {
            lock (_lock) return _lines.Count;
        }
    }

    /// <summary>Waits for a place at the host, at least `delay` or the setting's delay after the last start.</summary>
    public async Task<HostSlot> EnterAsync(string host, TimeSpan delay, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var waiter = new HostWaiter(LongerOf(delay));
        var line = Join(host, waiter);

        await using var registration = cancellationToken.Register(() => Leave(line, waiter, cancellationToken));

        return await waiter.Entry.Task;
    }

    /// <summary>Starts nothing at the host for the time it asked for, a minute at most.</summary>
    public void Close(string host, TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero) return;

        lock (_lock)
        {
            LineOf(host).Close(duration < LongestClosing ? duration : LongestClosing);
        }
    }

    private TimeSpan LongerOf(TimeSpan delay)
    {
        var configured = TimeSpan.FromMilliseconds(_options.CurrentValue.HostDelayMs);

        return delay > configured
            ? delay
            : configured;
    }

    private HostLine Join(string host, HostWaiter waiter)
    {
        lock (_lock)
        {
            var line = LineOf(host);
            line.Join(waiter);
            Advance(line);

            return line;
        }
    }

    private void Leave(HostLine line, HostWaiter waiter, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            if (!line.Leave(waiter)) return;

            waiter.Entry.SetCanceled(cancellationToken);
            Advance(line);
        }
    }

    private void Release(HostLine line)
    {
        lock (_lock)
        {
            line.Release();
            Advance(line);
        }
    }

    private void Wake(HostLine line)
    {
        lock (_lock)
        {
            Advance(line);
        }
    }

    private void Advance(HostLine line) =>
        line.Advance(_options.CurrentValue.HostConcurrency, () => new HostSlot(() => Release(line)));

    private HostLine LineOf(string host)
    {
        // `shop.com.` is `shop.com`
        host = host.TrimEnd('.');
        if (_lines.TryGetValue(host, out var known)) return known;

        var line = new HostLine(_clock, Wake);
        _lines[host] = line;

        return line;
    }

    private void RemoveIdleLines()
    {
        lock (_lock)
        {
            var idle = _lines
                .Where(entry => entry.Value.HasIdled(IdleLimit))
                .ToList();

            foreach (var (host, line) in idle)
            {
                _lines.Remove(host);
                line.Dispose();
            }
        }
    }

    public void Dispose()
    {
        _sweep.Dispose();

        lock (_lock)
        {
            foreach (var line in _lines.Values)
            {
                line.Dispose();
            }

            _lines.Clear();
        }
    }
}
