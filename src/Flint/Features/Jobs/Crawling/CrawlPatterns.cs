using Flint.Features.Fetching;

namespace Flint.Features.Jobs.Crawling;

/// <summary>
/// The path patterns of the crawls at work here, each built once: for every page anew, a hundred of them would take
/// longer than the page itself.
/// </summary>
internal sealed class CrawlPatterns : IDisposable
{
    // They hold what they learned about the addresses, half a megabyte per pattern
    private const int MostCrawls = 16;

    public static readonly TimeSpan IdleLimit = TimeSpan.FromMinutes(2);

    private readonly Lock _changing = new();

    private readonly Dictionary<Guid, Entry> _known = [];

    private readonly NetworkClock _clock;

    private readonly ITimer _sweep;

    public CrawlPatterns(NetworkClock clock)
    {
        _clock = clock;
        _sweep = clock.Provider.CreateTimer(_ => RemoveIdle(), null, IdleLimit, IdleLimit);
    }

    public PathPatterns Of(Guid jobId, CrawlRequest request)
    {
        Entry entry;

        lock (_changing)
        {
            if (!_known.TryGetValue(jobId, out entry!))
            {
                if (_known.Count == MostCrawls) RemoveLongestIdle();
                entry = new Entry(new Lazy<PathPatterns>(() => new PathPatterns(request)));
                _known.Add(jobId, entry);
            }

            entry.LastUsed = _clock.Now;
        }

        // Outside the lock, or the pages of other crawls would wait for it
        return entry.Patterns.Value;
    }

    private void RemoveLongestIdle()
    {
        var longest = _known.MinBy(entry => entry.Value.LastUsed);
        _known.Remove(longest.Key);
    }

    private void RemoveIdle()
    {
        lock (_changing)
        {
            var idle = _known
                .Where(entry => _clock.Since(entry.Value.LastUsed) >= IdleLimit)
                .Select(entry => entry.Key)
                .ToList();

            foreach (var jobId in idle)
            {
                _known.Remove(jobId);
            }
        }
    }

    public void Dispose() => _sweep.Dispose();

    private sealed class Entry(Lazy<PathPatterns> patterns)
    {
        public Lazy<PathPatterns> Patterns { get; } = patterns;

        public long LastUsed { get; set; }
    }
}
