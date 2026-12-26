using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace Crawlstone.Engine.Features.Proxies.Checking;

// Each waiting proxy once, imports behind all others, and no second test of a proxy beside one that runs
internal sealed class ProxyCheckQueue
{
    private readonly Lock _changing = new();

    // By lane, then by turn
    private readonly Channel<(int Lane, long Turn, Guid Id)> _entries =
        Channel.CreateUnboundedPrioritized<(int Lane, long Turn, Guid Id)>();

    private readonly Dictionary<Guid, (int Lane, bool IsSuspicion, bool IsOwed)> _waiting = [];

    private readonly Dictionary<Guid, int> _running = [];

    // Changed while their test ran, which may have begun with the old fields
    private readonly HashSet<Guid> _again = [];

    // Their turn came while a test of them ran that did not wait here
    private readonly HashSet<Guid> _held = [];

    private long _turn;

    public void Add(Guid id, ProxyCheckReason reason)
    {
        lock (_changing)
        {
            if (!_running.ContainsKey(id))
                Put(id, reason);
            else if (reason is ProxyCheckReason.Changed)
                _again.Add(id);
        }
    }

    // How many wait ahead of every import
    public int CountAhead()
    {
        lock (_changing) return _waiting.Values.Count(waiting => waiting.Lane == 0);
    }

    // Whoever takes one releases it, whatever became of it
    public async IAsyncEnumerable<WaitingCheck> ReadAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var (_, _, id) in _entries.Reader.ReadAllAsync(cancellationToken))
        {
            if (TryTake(id) is { } check) yield return check;
        }
    }

    // Notes a test that did not wait here, until it is released like the others
    public void Begin(Guid id)
    {
        lock (_changing) CountIn(id);
    }

    // Lets the proxy be queued again, and queues it when it changed meanwhile
    public void Release(Guid id)
    {
        lock (_changing)
        {
            if (--_running[id] > 0) return;

            _running.Remove(id);
            if (_held.Remove(id)) TakeTurn(id, _waiting[id].Lane);
            if (_again.Remove(id)) Put(id, ProxyCheckReason.Changed);
        }
    }

    // A suspicion beside another reason changes nothing, that test takes place in any case
    private void Put(Guid id, ProxyCheckReason reason)
    {
        var lane = reason is ProxyCheckReason.Imported ? 1 : 0;
        var isKnown = _waiting.TryGetValue(id, out var known);
        var isEarlier = !isKnown || lane < known.Lane;
        var isSuspicion = reason is ProxyCheckReason.Suspected && (!isKnown || known.IsSuspicion);

        var isOwed = reason switch
        {
            ProxyCheckReason.Imported or ProxyCheckReason.Owed => !isKnown || known.IsOwed,
            ProxyCheckReason.Suspected => known.IsOwed,
            _ => false
        };

        _waiting[id] = (isEarlier ? lane : known.Lane, isSuspicion, isOwed);
        if (isEarlier) TakeTurn(id, lane);
    }

    private void TakeTurn(Guid id, int lane) => _entries.Writer.TryWrite((lane, ++_turn, id));

    // One that moved to the other lane has two entries, of which the first counts
    private WaitingCheck? TryTake(Guid id)
    {
        lock (_changing)
        {
            if (!_waiting.TryGetValue(id, out var waiting)) return null;

            if (_running.ContainsKey(id))
            {
                _held.Add(id);
                return null;
            }

            _waiting.Remove(id);
            CountIn(id);

            return new WaitingCheck(id, waiting.IsSuspicion, waiting.IsOwed);
        }
    }

    private void CountIn(Guid id) => _running[id] = _running.GetValueOrDefault(id) + 1;
}
