using System.Diagnostics.CodeAnalysis;

namespace Flint.Components.Ui.DataDisplay;

/// <summary>
/// A keyset source's pages, walked in order, so Virtualize's index ranges map onto whole pages. A keyset source only
/// walks forward, so one request walks at most <see cref="MaxWalk"/> new pages and the table asks again for rows
/// still short, unless a newer request cancelled it. The cache keeps every walked page's cursor and size, but the rows
/// of about <see cref="MaxLoadedRows"/> only, the first page and those nearest the rows asked for last; a dropped page
/// comes back from its cursor.
/// </summary>
internal sealed class KeysetPageCache<TItem> : IDisposable
{
    /// <summary>The most new pages one request walks, so a jump to the end of a long source loads in steps.</summary>
    public const int MaxWalk = 20;

    /// <summary>The rows the cache holds before it drops the pages farthest from the rows asked for last.</summary>
    public const int MaxLoadedRows = 2_000;

    private readonly CancellationTokenSource _lifetime = new();

    // Every walked page in the order of its rows, and the ones among them that hold their rows
    private readonly List<Page> _pages = [];

    private readonly List<Page> _loaded = [];

    // The rows each caller still waits for, whose pages the cache never drops
    private readonly List<Rows> _waiting = [];

    private readonly DataTableItemsProvider<TItem> _provider;

    private readonly CancellationToken _token;

    private DataTableRequest? _next;

    private Task? _fetching;

    private int _loadedRows;

    // The rows asked for last, whose nearest pages stay longest
    private Rows _asked;

    public KeysetPageCache(DataTableItemsProvider<TItem> provider, DataTableRequest first)
    {
        _provider = provider;
        _token = _lifetime.Token;
        _next = first;
    }

    /// <summary>The rows walked so far, whether the cache still holds them or dropped them.</summary>
    public int Count { get; private set; }

    /// <summary>True once the source returned its last page.</summary>
    public bool IsComplete => _next is null;

    /// <summary>
    /// True once a page failed to load, or a dropped page came back with fewer rows than it had; the cache fetches
    /// nothing more.
    /// </summary>
    public bool Failed { get; private set; }

    /// <summary>The source's count as its latest page stated it, or null while no page stated one.</summary>
    public int? TotalCount { get; private set; }

    /// <summary>
    /// Fetches what the rows from start need: the dropped pages among them, and new pages up to their end, at most
    /// <see cref="MaxWalk"/>. It ends early when the source ends or fails or the cache is disposed, and throws when
    /// ct is cancelled, leaving the page in flight to finish for the next caller.
    /// </summary>
    public async Task EnsureAsync(int start, int count, CancellationToken ct)
    {
        var end = start + count;
        var walked = 0;
        var rows = new Rows(start, end);

        _asked = rows;
        _waiting.Add(rows);

        try
        {
            while (NextFetch(start, end, walked) is { } fetch)
            {
                // Every caller waits on the one fetch in flight, so a page is never asked for twice
                if (_fetching is null or { IsCompleted: true })
                {
                    _fetching = FetchAsync(fetch);
                    if (fetch.Dropped is null) walked++;
                }

                await _fetching.WaitAsync(ct);
            }
        }
        finally
        {
            _waiting.Remove(rows);
        }
    }

    // A dropped page among the rows asked for comes first, then the next new page while the walk falls short of them
    private Fetch? NextFetch(int start, int end, int walked)
    {
        if (Failed || _token.IsCancellationRequested) return null;
        if (PagesIn(start, end).FirstOrDefault(IsDropped) is { } dropped) return new Fetch(dropped.Request, dropped);
        if (Count < end && walked < MaxWalk && _next is { } next) return new Fetch(next, Dropped: null);

        return null;
    }

    private async Task FetchAsync(Fetch fetch)
    {
        var page = await FetchPageAsync(fetch.Request);
        if (page is null || _token.IsCancellationRequested) return;

        if (fetch.Dropped is { } dropped) Restore(dropped, page);
        else Append(fetch.Request, page);

        TotalCount = page.TotalCount ?? TotalCount;
        DropFarPages();
    }

    // Null when the page failed, or when the cache was disposed while it loaded
    private async Task<DataTablePage<TItem>?> FetchPageAsync(DataTableRequest request)
    {
        try
        {
            return await _provider(request, _token);
        }
        catch (OperationCanceledException) when (_token.IsCancellationRequested)
        {
            // Disposed while the page loaded, so nobody reads this cache any more
            return null;
        }
        catch (Exception)
        {
            // The table shows its error state instead, which loads again in a new cache
            Failed = true;
            return null;
        }
    }

    private void Append(DataTableRequest request, DataTablePage<TItem> page)
    {
        var walkedPage = new Page(request, Count, page.Items.Count)
        {
            Items = page.Items
        };

        _pages.Add(walkedPage);
        Hold(walkedPage);

        Count = walkedPage.End;
        _next = NextAfter(request, page);
    }

    // A source that changed since cannot fill the rows a dropped page had, and Retry loads it again from the start
    private void Restore(Page dropped, DataTablePage<TItem> page)
    {
        if (page.Items.Count < dropped.Count)
        {
            Failed = true;
            return;
        }

        dropped.Items = [.. page.Items.Take(dropped.Count)];
        Hold(dropped);
    }

    private void Hold(Page page)
    {
        _loaded.Add(page);
        _loadedRows += page.Count;
    }

    // Past the limit the page farthest from the rows asked for goes first; a page a caller waits for always stays
    private void DropFarPages()
    {
        while (_loadedRows > MaxLoadedRows && FarthestLoaded() is { } page)
        {
            page.Items = null;
            _loaded.Remove(page);
            _loadedRows -= page.Count;
        }
    }

    // The first page has no cursor to come back from: a source that grew meanwhile would answer with other rows
    private Page? FarthestLoaded() =>
        _loaded
            .Where(page => page.Request.Cursor is not null && DistanceToAsked(page) > 0)
            .MaxBy(DistanceToAsked);

    // Above zero for a page outside the rows: one that ends where they start is 1 away
    private int DistanceToAsked(Page page) =>
        _waiting.Any(rows => Overlaps(page, rows))
            ? 0
            : Distance(page, _asked);

    private static bool Overlaps(Page page, Rows rows) => page.Start < rows.End && page.End > rows.Start;

    private static int Distance(Page page, Rows rows) => Math.Max(rows.Start - page.End + 1, page.Start - rows.End + 1);

    private static DataTableRequest? NextAfter(DataTableRequest request, DataTablePage<TItem> page) =>
        IsNewCursor(request, page, out var cursor)
            ? new DataTableRequest(cursor, request.Count, request.Sort)
            : null;

    // The last page has no cursor; one without rows, or naming its own cursor again, would walk forever, so ends too
    private static bool IsNewCursor(
        DataTableRequest request, DataTablePage<TItem> page, [NotNullWhen(true)] out string? cursor)
    {
        cursor = page.NextCursor;
        return cursor is not null && page.Items.Count > 0 && cursor != request.Cursor;
    }

    private static bool IsDropped(Page page) => page.Items is null;

    /// <summary>The rows held from start on, up to count or the first row dropped or not walked yet.</summary>
    public IReadOnlyList<TItem> Slice(int start, int count)
    {
        var rows = new List<TItem>();

        foreach (var page in PagesIn(start, start + count))
        {
            if (page.Items is not { } items) break;

            var from = Math.Max(start - page.Start, 0);
            var take = Math.Min(page.Count - from, count - rows.Count);
            var held = items
                .Skip(from)
                .Take(take);

            rows.AddRange(held);
        }

        return rows;
    }

    private IEnumerable<Page> PagesIn(int start, int end) =>
        _pages
            .SkipWhile(page => page.End <= start)
            .TakeWhile(page => page.Start < end);

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
    }

    // A fetch of the next new page, or of a page the cache dropped
    private sealed record Fetch(DataTableRequest Request, Page? Dropped);

    // The rows a caller asked for, from Start up to End, which is past the last
    private readonly record struct Rows(int Start, int End);

    // A walked page: its request and its rows' place, which stay fixed, and its rows while the cache holds them
    private sealed class Page(DataTableRequest request, int start, int count)
    {
        public DataTableRequest Request { get; } = request;

        public int Start { get; } = start;

        public int Count { get; } = count;

        public int End => Start + Count;

        public IReadOnlyList<TItem>? Items { get; set; }
    }
}
