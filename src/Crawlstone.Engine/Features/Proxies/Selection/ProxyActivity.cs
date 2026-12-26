namespace Crawlstone.Engine.Features.Proxies.Selection;

/// <summary>
/// What this instance does with its proxies right now, and which site stays with which.
/// </summary>
public sealed class ProxyActivity(TimeProvider time)
{
    // Sites beyond it are rare and only lose their proxy, not their page
    private const int MostHosts = 10_000;

    private readonly Lock _changing = new();

    private readonly Dictionary<Guid, int> _running = [];

    private readonly Dictionary<Guid, long> _turns = [];

    private readonly Dictionary<string, (Guid ProxyId, DateTimeOffset At)> _ofHosts = [];

    private long _turn;

    public int RunningOf(Guid id)
    {
        lock (_changing) return _running.GetValueOrDefault(id);
    }

    /// <summary>
    /// Counts up with every choice, so the proxy chosen longest ago has the lowest.
    /// </summary>
    public long TurnOf(Guid id)
    {
        lock (_changing) return _turns.GetValueOrDefault(id);
    }

    public void Choose(Guid id)
    {
        lock (_changing) _turns[id] = ++_turn;
    }

    /// <summary>
    /// The proxy the site was fetched through within <paramref name="lifetime"/>, <c>null</c> for none.
    /// </summary>
    public Guid? StickyOf(string host, TimeSpan lifetime)
    {
        lock (_changing)
        {
            return _ofHosts.TryGetValue(host, out var sticky) && time.GetUtcNow() - sticky.At < lifetime
                ? sticky.ProxyId
                : null;
        }
    }

    /// <summary>
    /// Counts a request through the proxy as running until the result is disposed.
    /// </summary>
    public IDisposable Enter(Guid id)
    {
        lock (_changing) _running[id] = _running.GetValueOrDefault(id) + 1;

        return new Request(this, id);
    }

    public void Stay(string host, Guid id)
    {
        lock (_changing)
        {
            if (_ofHosts.Count >= MostHosts && !_ofHosts.ContainsKey(host)) _ofHosts.Clear();
            _ofHosts[host] = (id, time.GetUtcNow());
        }
    }

    public void Leave(string host, Guid id)
    {
        lock (_changing)
        {
            if (_ofHosts.TryGetValue(host, out var sticky) && sticky.ProxyId == id) _ofHosts.Remove(host);
        }
    }

    private void Exit(Guid id)
    {
        lock (_changing)
        {
            if (--_running[id] == 0) _running.Remove(id);
        }
    }

    private sealed class Request(ProxyActivity activity, Guid id) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0) activity.Exit(id);
        }
    }
}
