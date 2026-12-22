using Flint.Features.Scraping.Requests;

namespace Flint.Features.Jobs.Crawling.Sitemaps;

/// <summary>
/// What the sitemaps of one site brought so far: the pages that `admit` lets through, each once, and `most` of them;
/// and the files that are still to be read.
/// </summary>
internal sealed class SitemapReading(
    CrawlRequest request, Func<IEnumerable<Uri>, IEnumerable<FoundPage>> admit, int most)
{
    public const int MostFiles = 200;

    // For all files together, without what they wait before they are asked for
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(60);

    // An index in an index in an index
    private const int DeepestIndex = 3;

    // Those that wait too, since each of 200 files can name 100,000 more
    private readonly HashSet<string> _files = new(StringComparer.Ordinal);

    private readonly Queue<(Uri File, int Depth)> _waiting = new();

    private readonly HashSet<string> _keys = new(StringComparer.Ordinal);

    private readonly List<FoundPage> _pages = [];

    private int _depth;

    private TimeSpan _spent;

    public CrawlRequest Request { get; } = request;

    /// <summary>What a file waits for before it is asked for, held until the result is disposed.</summary>
    public required Func<Uri, CancellationToken, Task<IAsyncDisposable>> Enter { get; init; }

    public IReadOnlyList<FoundPage> Pages => _pages;

    public bool IsEmpty => _pages.Count == 0;

    public int WaitingFiles => _waiting.Count;

    public TimeSpan TimeLeft => Limit - _spent;

    private bool IsFull => _pages.Count >= most;

    /// <summary>Starts with these files, unless they were read before.</summary>
    public void Start(IEnumerable<Uri> files) => Enqueue(files, depth: 0);

    public void Spend(TimeSpan time) => _spent += time;

    /// <summary>The next file to read; null when none or no time is left, or there are enough pages.</summary>
    public Uri? TakeFile()
    {
        if (IsFull || TimeLeft <= TimeSpan.Zero || !_waiting.TryDequeue(out var next)) return null;

        _depth = next.Depth;
        return next.File;
    }

    /// <summary>What the file taken last holds.</summary>
    public void Add(SitemapFile content, CancellationToken cancellationToken)
    {
        var urls = UntilCancelled(content.Pages, cancellationToken);

        foreach (var page in admit(urls))
        {
            if (IsFull) return;
            if (_keys.Add(page.Key)) _pages.Add(page);
        }

        if (_depth < DeepestIndex) Enqueue(content.Files, _depth + 1);
    }

    // The patterns of a crawl can take many seconds for a hundred thousand of them
    private static IEnumerable<Uri> UntilCancelled(IEnumerable<Uri> urls, CancellationToken cancellationToken)
    {
        foreach (var url in urls)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return url;
        }
    }

    private void Enqueue(IEnumerable<Uri> files, int depth)
    {
        foreach (var file in files)
        {
            if (_files.Count == MostFiles) return;
            if (TargetUrl.IsWeb(file) && _files.Add(file.AbsoluteUri)) _waiting.Enqueue((file, depth));
        }
    }
}
