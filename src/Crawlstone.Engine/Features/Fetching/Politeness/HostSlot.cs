namespace Crawlstone.Engine.Features.Fetching.Politeness;

// A place at a host, given back once when disposed
internal sealed class HostSlot(Action release) : IDisposable
{
    private int _released;

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _released, 1) != 0) return;

        release();
    }
}
