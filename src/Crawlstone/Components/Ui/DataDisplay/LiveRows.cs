using Crawlstone.Infrastructure.Live;

namespace Crawlstone.Components.Ui.DataDisplay;

/// <summary>
/// The rows of a <see cref="DataTable{TItem}"/> that others add to while someone reads them. News is counted and shown
/// when asked for, so a row never moves on its own; only a table without rows shows it at once. A page gives the
/// table <see cref="Provider"/>, calls <see cref="Show"/> for each new filter and offers <see cref="NewCount"/> with a
/// <see cref="NewRowsButton"/>. With a <see cref="RowRefresh{TItem}"/>, and the table given these rows as its
/// <c>Live</c>, the rows on screen also change where they stand: none moves, comes or goes.
/// </summary>
public sealed class LiveRows<TItem> : IDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(500);

    private readonly Action _render;

    private readonly LiveRefresh _live;

    private readonly IDisposable _heard;

    // How many updates came, so the table knows which of its rows may be old
    private long _version;

    private View? _view;

    /// <summary>`invoke` and `render` are the page's own InvokeAsync and StateHasChanged.</summary>
    public LiveRows(
        ILiveFeed feed, TimeProvider time, string topic, Func<Func<Task>, Task> invoke, Action render,
        RowRefresh<TItem>? refresh = null)
    {
        _render = render;
        Refresh = refresh;

        // Subscribed first, so the refresh an update asks for already counts it
        _heard = feed.Subscribe(topic, _ =>
        {
            Interlocked.Increment(ref _version);
            return Task.CompletedTask;
        });

        _live = new LiveRefresh(feed, time, Interval, ct => invoke(() => FollowAsync(ct)), topic);
    }

    /// <summary>Null until the first <see cref="Show"/>, while which the table loads.</summary>
    public DataTableItemsProvider<TItem>? Provider => _view?.Provider;

    /// <summary>How many rows the first page is missing, up to <see cref="NewRowsButton.MaxCounted"/>.</summary>
    public int NewCount => _view?.NewCount ?? 0;

    internal RowRefresh<TItem>? Refresh { get; }

    internal long Version => Interlocked.Read(ref _version);

    // The table's part of a refresh, null while no table shows these rows
    internal Func<CancellationToken, Task>? RefreshShown { get; set; }

    // The table's part of a source that grew, given how many rows it holds by now
    internal Func<int, Task>? GrowShown { get; set; }

    /// <summary>For the table, which found rows on screen that may be old.</summary>
    internal void RequestRefresh() => _live.Request();

    /// <summary>
    /// Shows the rows of another source from the first page on. `countNew` gets the first page shown and says how many
    /// rows would join it, counted up to the number it is given.
    /// </summary>
    public void Show(
        DataTableItemsProvider<TItem> load, Func<DataTablePage<TItem>, int, CancellationToken, Task<int>> countNew)
        => Use(new View(load, countNew));

    /// <summary>
    /// Shows the rows of a source that only grows at its end, where new rows move none: they join by themselves.
    /// `count` says how many rows it holds, and `load` states each page's <see cref="DataTablePage{TItem}.EndCursor"/>.
    /// </summary>
    public void ShowGrowing(DataTableItemsProvider<TItem> load, Func<CancellationToken, Task<int>> count)
        => Use(new View(load, countNew: null) { Count = count });

    /// <summary>Loads the rows again from the first page, with the new ones among them.</summary>
    public void ShowNew()
    {
        if (_view is { } view) Use(new View(view.Load, view.CountNew) { Count = view.Count });
    }

    private void Use(View view)
    {
        view.Provider = (request, ct) => LoadAsync(view, request, ct);
        _view = view;
    }

    private async ValueTask<DataTablePage<TItem>> LoadAsync(
        View view, DataTableRequest request, CancellationToken ct)
    {
        if (request.Cursor is not null) return await view.Load(request, ct);

        Forget(view);
        var page = await view.Load(request, ct);

        // A newer first page took over, and this one isn't shown
        ct.ThrowIfCancellationRequested();
        view.FirstPage = page;
        if (view.HasMissedNews) RequestAgain(view);

        return page;
    }

    // A page that loads again, for a retry or another order, holds what was new until now
    private void Forget(View view)
    {
        view.FirstPage = null;
        if (view.NewCount == 0) return;

        view.NewCount = 0;
        _render();
    }

    private void RequestAgain(View view)
    {
        view.HasMissedNews = false;
        _live.Request();
    }

    private async Task FollowAsync(CancellationToken cancellationToken)
    {
        if (_view is not { } view) return;

        // A page that loads is left to load, and one that failed to the reader's retry
        if (view.FirstPage is not { } page)
        {
            view.HasMissedNews = true;
            return;
        }

        if (view.Count is { } total)
        {
            await GrowAsync(view, page, total, cancellationToken);
            return;
        }

        var isEmpty = page.Items.Count == 0;
        var atMost = isEmpty ? 1 : NewRowsButton.MaxCounted;
        var count = await view.CountNew!(page, atMost, cancellationToken);

        // Another first page took over meanwhile, or the reader left
        if (_view != view || view.FirstPage != page || cancellationToken.IsCancellationRequested) return;

        if (!isEmpty) view.NewCount = count;
        else if (count > 0) ShowNew();
        else return;

        _render();
        if (!isEmpty && RefreshShown is { } refreshShown) await refreshShown(cancellationToken);
    }

    // Nothing moves as the end grows, so the table takes it at once; a table without rows loads them anew
    private async Task GrowAsync(
        View view, DataTablePage<TItem> page, Func<CancellationToken, Task<int>> count,
        CancellationToken cancellationToken)
    {
        var total = await count(cancellationToken);
        if (_view != view || view.FirstPage != page || cancellationToken.IsCancellationRequested) return;

        if (page.Items.Count == 0)
        {
            if (total == 0) return;

            ShowNew();
            _render();
            return;
        }

        if (GrowShown is { } growShown) await growShown(total);
        if (RefreshShown is { } refreshShown) await refreshShown(cancellationToken);
    }

    public void Dispose()
    {
        _heard.Dispose();
        _live.Dispose();
    }

    // One first page and what is known of it, so whatever still runs for an older one changes nothing here
    private sealed class View(
        DataTableItemsProvider<TItem> load, Func<DataTablePage<TItem>, int, CancellationToken, Task<int>>? countNew)
    {
        public DataTableItemsProvider<TItem> Load { get; } = load;

        // Counts the rows that would join the first page; a source that grows at its end has `Count` instead
        public Func<DataTablePage<TItem>, int, CancellationToken, Task<int>>? CountNew { get; } = countNew;

        public Func<CancellationToken, Task<int>>? Count { get; init; }

        public DataTableItemsProvider<TItem>? Provider { get; set; }

        // Null while it loads and after it failed
        public DataTablePage<TItem>? FirstPage { get; set; }

        public bool HasMissedNews { get; set; }

        public int NewCount { get; set; }
    }
}
