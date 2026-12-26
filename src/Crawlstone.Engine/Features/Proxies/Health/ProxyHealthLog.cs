namespace Crawlstone.Engine.Features.Proxies.Health;

/// <summary>
/// Collects what became of proxies since the last write, so a page never waits for that write.
/// </summary>
public sealed class ProxyHealthLog
{
    private readonly Lock _changing = new();

    private Dictionary<Guid, ProxyHealthChange> _pending = [];

    public void Add(ProxyHealthChange change)
    {
        lock (_changing)
        {
            _pending[change.Id] = _pending.TryGetValue(change.Id, out var known)
                ? known.Then(change)
                : change;
        }
    }

    /// <summary>
    /// Hands over what is pending.
    /// Whoever can't write it gives it back with <see cref="Return"/>.
    /// </summary>
    public IReadOnlyCollection<ProxyHealthChange> Take()
    {
        lock (_changing)
        {
            var taken = _pending;
            _pending = [];

            return taken.Values;
        }
    }

    public void Return(IReadOnlyCollection<ProxyHealthChange> changes)
    {
        lock (_changing)
        {
            foreach (var change in changes)
            {
                _pending[change.Id] = _pending.TryGetValue(change.Id, out var newer)
                    ? change.Then(newer)
                    : change;
            }
        }
    }
}
