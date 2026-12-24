using Crawlstone.Engine.Features.Scraping.Requests;

namespace Crawlstone.Engine.Features.Mapping.Sitemaps;

/// <summary>
/// What the sitemaps of one site brought so far: the pages that `admit` lets through, each once, and `most` of them;
/// and the files that are still to be read.
/// </summary>
internal sealed class SitemapReading(
    SitemapOwner owner, Func<IEnumerable<ListedPage>, IEnumerable<SitemapPage>> admit, int most)
{
    public const int MostFiles = 200;

    // An index in an index in an index
    private const int DeepestIndex = 3;

    // Those that wait too, since each of 200 files can name 100,000 more
    private readonly HashSet<string> _files = new(StringComparer.Ordinal);

    private readonly Queue<(Uri File, int Depth)> _waiting = new();

    private readonly HashSet<string> _keys = new(StringComparer.Ordinal);

    private readonly List<SitemapPage> _pages = [];

    private int _depth;

    private bool _areGuesses;

    private TimeSpan _spent;

    public SitemapOwner Owner { get; } = owner;

    /// <summary>What a file waits for before it is asked for, held until the result is disposed.</summary>
    public required Func<Uri, CancellationToken, Task<IAsyncDisposable>> Enter { get; init; }

    /// <summary>For all files together, without what they wait before they are asked for.</summary>
    public TimeSpan Limit { get; init; } = TimeSpan.FromSeconds(60);

    public SitemapCaching Caching { get; init; }

    public IReadOnlyList<SitemapPage> Pages => _pages;

    public bool IsEmpty => _pages.Count == 0;

    public int WaitingFiles => _waiting.Count;

    /// <summary>Whether a file was left out, or read in part.</summary>
    public bool HasGaps { get; private set; }

    public TimeSpan TimeLeft => Limit - _spent;

    private bool IsFull => _pages.Count >= most;

    /// <summary>Starts with these files, unless they were read before. A site that names them has them.</summary>
    public void Start(IEnumerable<Uri> files, bool areNamed)
    {
        _areGuesses = !areNamed;
        Enqueue(files, depth: 0);
    }

    public void Spend(TimeSpan time) => _spent += time;

    /// <summary>The next file to read; null when none or no time is left, or there are enough pages.</summary>
    public Uri? TakeFile()
    {
        if (IsFull || TimeLeft <= TimeSpan.Zero || !_waiting.TryDequeue(out var next)) return null;

        _depth = next.Depth;
        return next.File;
    }

    /// <summary>Whether the site never named the file taken last.</summary>
    public bool IsGuess => _areGuesses && _depth == 0;

    /// <summary>The file taken last can't be read, though the site may have it.</summary>
    public void Miss() => HasGaps = true;

    /// <summary>What the file taken last holds.</summary>
    public void Add(SitemapFile content, CancellationToken cancellationToken)
    {
        var pages = UntilCancelled(content.Pages, cancellationToken);

        // Many sites answer with a page of theirs where they have no sitemap
        var isOtherPage = IsGuess && content.IsEmpty;
        if (!content.IsWhole && !isOtherPage) HasGaps = true;

        foreach (var page in admit(pages))
        {
            if (IsFull) return;
            if (_keys.Add(page.Key)) _pages.Add(page);
        }

        if (_depth < DeepestIndex)
            Enqueue(content.Files, _depth + 1);
        else if (content.Files.Any(IsNew))
            HasGaps = true;
    }

    // The patterns of a crawl can take many seconds for a hundred thousand of them
    private static IEnumerable<ListedPage> UntilCancelled(
        IEnumerable<ListedPage> pages, CancellationToken cancellationToken)
    {
        foreach (var page in pages)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return page;
        }
    }

    private void Enqueue(IEnumerable<Uri> files, int depth)
    {
        foreach (var file in files.Where(IsNew))
        {
            if (_files.Count == MostFiles)
            {
                HasGaps = true;
                return;
            }

            _files.Add(file.AbsoluteUri);
            _waiting.Enqueue((file, depth));
        }
    }

    private bool IsNew(Uri file) => TargetUrl.IsWeb(file) && !_files.Contains(file.AbsoluteUri);
}
