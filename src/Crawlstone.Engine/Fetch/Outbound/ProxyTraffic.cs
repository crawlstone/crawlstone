namespace Crawlstone.Engine.Fetch.Outbound;

/// <summary>
/// The bytes that went to and from proxies of the pool, as whoever sells them counts: tunnels and encryption included.
/// </summary>
public sealed class ProxyTraffic
{
    private long _bytes;

    /// <summary>
    /// What was counted so far, both ways together.
    /// </summary>
    public long Bytes => Interlocked.Read(ref _bytes);

    internal void Add(long bytes) => Interlocked.Add(ref _bytes, bytes);

    // What was counted since the last time, which counts from zero again
    internal long Take() => Interlocked.Exchange(ref _bytes, 0);
}
