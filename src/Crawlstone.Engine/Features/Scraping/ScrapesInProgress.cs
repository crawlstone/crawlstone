namespace Crawlstone.Engine.Features.Scraping;

/// <summary>
/// How many of the scrapes callers wait for run right now, on this instance.
/// </summary>
public sealed class ScrapesInProgress
{
    private int _count;

    public int Count => Volatile.Read(ref _count);

    /// <summary>
    /// Counts one more until the result is disposed.
    /// </summary>
    public IDisposable Add()
    {
        Interlocked.Increment(ref _count);
        return new Scrape(this);
    }

    private sealed class Scrape(ScrapesInProgress all) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0) Interlocked.Decrement(ref all._count);
        }
    }
}
