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

    // An index in an index in an index
    private const int DeepestIndex = 3;

    // Those that wait too, since each of 200 files can name 100,000 more
    private readonly HashSet<string> _files = new(StringComparer.Ordinal);

    private readonly Queue<(Uri File, int Depth)> _waiting = new();

    private readonly HashSet<string> _keys = new(StringComparer.Ordinal);

    private readonly List<FoundPage> _pages = [];

    private int _depth;

    public CrawlRequest Request { get; } = request;

    public IReadOnlyList<FoundPage> Pages => _pages;

    public bool IsEmpty => _pages.Count == 0;

    public int WaitingFiles => _waiting.Count;

    private bool IsFull => _pages.Count >= most;

    /// <summary>Starts with these files, unless they were read before.</summary>
    public void Start(IEnumerable<Uri> files) => Enqueue(files, depth: 0);

    /// <summary>The next file to read; null when none is left or there are enough pages.</summary>
    public Uri? TakeFile()
    {
        if (IsFull || !_waiting.TryDequeue(out var next)) return null;

        _depth = next.Depth;
        return next.File;
    }

    /// <summary>What the file taken last holds.</summary>
    public void Add(SitemapFile content)
    {
        foreach (var page in admit(content.Pages))
        {
            if (IsFull) return;
            if (_keys.Add(page.Key)) _pages.Add(page);
        }

        if (_depth < DeepestIndex) Enqueue(content.Files, _depth + 1);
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
