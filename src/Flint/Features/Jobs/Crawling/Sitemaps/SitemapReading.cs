using Flint.Features.Scraping.Requests;

namespace Flint.Features.Jobs.Crawling.Sitemaps;

/// <summary>
/// What the sitemaps of one site brought so far: the pages that `admit` lets through, each once, and `most` of them.
/// </summary>
internal sealed class SitemapReading(
    CrawlRequest request, Func<IEnumerable<Uri>, IEnumerable<FoundPage>> admit, int most)
{
    private readonly HashSet<string> _files = new(StringComparer.Ordinal);

    private readonly HashSet<string> _keys = new(StringComparer.Ordinal);

    private readonly List<FoundPage> _pages = [];

    public CrawlRequest Request { get; } = request;

    public IReadOnlyList<FoundPage> Pages => _pages;

    public bool IsEmpty => _pages.Count == 0;

    public bool IsFull => _pages.Count >= most;

    /// <summary>False for a file that was read before, is out of reach or one too many.</summary>
    public bool Begin(Uri file, int mostFiles) =>
        TargetUrl.IsWeb(file) && _files.Count < mostFiles && _files.Add(file.AbsoluteUri);

    public void Add(IEnumerable<Uri> urls)
    {
        foreach (var page in admit(urls))
        {
            if (IsFull) return;
            if (_keys.Add(page.Key)) _pages.Add(page);
        }
    }
}
