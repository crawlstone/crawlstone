namespace Crawlstone.Engine.Features.Fetching.Politeness;

/// <summary>A place at a host, given back once when disposed.</summary>
internal sealed class HostSlot(Action release) : IDisposable
{
    private int _released;

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _released, 1) != 0) return;

        release();
    }
}
