using Crawlstone.Engine.Features.Fetching;

namespace Crawlstone.Engine.Features.Jobs.Crawling;

/// <summary>
/// The path patterns of the crawls at work here, each built once: for every page anew, a hundred of them would take
/// longer than the page itself.
/// </summary>
internal sealed class CrawlPatterns : IDisposable
{
    // They hold what they learned about the addresses, half a megabyte per pattern; a crawl can have this many
    public const int Most = 2 * PathPatterns.MostPatterns;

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
        // They cost nothing, and would take the place of others
        if (request.IncludePaths.Count + request.ExcludePaths.Count == 0) return new PathPatterns(request);

        Entry entry;

        lock (_changing)
        {
            if (!_known.TryGetValue(jobId, out entry!))
            {
                entry = new Entry(request);
                MakeRoomFor(entry.Count);
                _known.Add(jobId, entry);
            }

            entry.LastUsed = _clock.Now;
        }

        // Outside the lock, or the pages of other crawls would wait for it
        return entry.Patterns.Value;
    }

    private void MakeRoomFor(int count)
    {
        var held = _known.Values.Sum(entry => entry.Count);

        foreach (var (jobId, entry) in _known.OrderBy(entry => entry.Value.LastUsed).ToList())
        {
            if (held + count <= Most) return;

            _known.Remove(jobId);
            held -= entry.Count;
        }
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

    private sealed class Entry(CrawlRequest request)
    {
        public Lazy<PathPatterns> Patterns { get; } = new(() => new PathPatterns(request));

        public int Count { get; } = request.IncludePaths.Count + request.ExcludePaths.Count;

        public long LastUsed { get; set; }
    }
}
