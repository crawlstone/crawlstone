using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace Flint.Features.Proxies.Checking;

/// <summary>The proxies that wait for a test, each of them once, those of an import behind all others.</summary>
internal sealed class ProxyCheckQueue
{
    private readonly Lock _changing = new();

    // By lane, then by turn
    private readonly Channel<(int Lane, long Turn, Guid Id)> _entries =
        Channel.CreateUnboundedPrioritized<(int Lane, long Turn, Guid Id)>();

    private readonly Dictionary<Guid, int> _laneOf = [];

    private long _turn;

    public void Add(Guid id, bool isImported)
    {
        var lane = isImported ? 1 : 0;

        lock (_changing)
        {
            if (_laneOf.TryGetValue(id, out var known) && known <= lane) return;

            _laneOf[id] = lane;
            _entries.Writer.TryWrite((lane, ++_turn, id));
        }
    }

    /// <summary>How many wait ahead of every import.</summary>
    public int CountAhead()
    {
        lock (_changing) return _laneOf.Values.Count(lane => lane == 0);
    }

    /// <summary>The waiting proxies as they come in; one that is handed out can be added again.</summary>
    public async IAsyncEnumerable<Guid> ReadAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var (_, _, id) in _entries.Reader.ReadAllAsync(cancellationToken))
        {
            if (TryTake(id)) yield return id;
        }
    }

    // One that moved to the other lane has two entries, of which the first counts
    private bool TryTake(Guid id)
    {
        lock (_changing) return _laneOf.Remove(id);
    }
}
