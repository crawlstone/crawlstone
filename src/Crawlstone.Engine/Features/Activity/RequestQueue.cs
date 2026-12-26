using System.Threading.Channels;

namespace Crawlstone.Engine.Features.Activity;

/// <summary>
/// Records on their way to the database, in memory and bounded, so a request never waits for one.
/// </summary>
public sealed class RequestQueue
{
    // Some minutes of a busy instance; past it a database that is down costs records instead of memory
    public const int Capacity = 5_000;

    private readonly Channel<RequestRecord> _records = Channel.CreateBounded<RequestRecord>(Capacity);

    private long _dropped;

    public int Count => _records.Reader.Count;

    /// <summary>
    /// Queues a record, and drops it when the queue is full.
    /// </summary>
    public void Add(RequestRecord record)
    {
        if (!_records.Writer.TryWrite(record)) Interlocked.Increment(ref _dropped);
    }

    /// <summary>
    /// Waits until there is a record to take.
    /// </summary>
    public async Task WaitAsync(CancellationToken cancellationToken) =>
        await _records.Reader.WaitToReadAsync(cancellationToken);

    public IReadOnlyList<RequestRecord> Take(int count)
    {
        var taken = new List<RequestRecord>();

        while (taken.Count < count && _records.Reader.TryRead(out var record))
        {
            taken.Add(record);
        }

        return taken;
    }

    /// <summary>
    /// How many records found no room since the last call.
    /// </summary>
    public long TakeDropped() => Interlocked.Exchange(ref _dropped, 0);
}
