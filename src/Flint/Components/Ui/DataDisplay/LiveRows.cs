using Flint.Infrastructure.Live;

namespace Flint.Components.Ui.DataDisplay;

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

    /// <summary>For the table, which found rows on screen that may be old.</summary>
    internal void RequestRefresh() => _live.Request();

    /// <summary>
    /// Shows the rows of another source from the first page on. `countNew` gets the first page shown and says how many
    /// rows would join it, counted up to the number it is given.
    /// </summary>
    public void Show(
        DataTableItemsProvider<TItem> load, Func<DataTablePage<TItem>, int, CancellationToken, Task<int>> countNew)
    {
        var view = new View(load, countNew);
        view.Provider = (request, ct) => LoadAsync(view, request, ct);

        _view = view;
    }

    /// <summary>Loads the rows again from the first page, with the new ones among them.</summary>
    public void ShowNew()
    {
        if (_view is { } view) Show(view.Load, view.CountNew);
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

        var isEmpty = page.Items.Count == 0;
        var atMost = isEmpty ? 1 : NewRowsButton.MaxCounted;
        var count = await view.CountNew(page, atMost, cancellationToken);

        // Another first page took over meanwhile, or the reader left
        if (_view != view || view.FirstPage != page || cancellationToken.IsCancellationRequested) return;

        if (!isEmpty) view.NewCount = count;
        else if (count > 0) ShowNew();
        else return;

        _render();
        if (!isEmpty && RefreshShown is { } refreshShown) await refreshShown(cancellationToken);
    }

    public void Dispose()
    {
        _heard.Dispose();
        _live.Dispose();
    }

    // One first page and what is known of it, so whatever still runs for an older one changes nothing here
    private sealed class View(
        DataTableItemsProvider<TItem> load, Func<DataTablePage<TItem>, int, CancellationToken, Task<int>> countNew)
    {
        public DataTableItemsProvider<TItem> Load { get; } = load;

        public Func<DataTablePage<TItem>, int, CancellationToken, Task<int>> CountNew { get; } = countNew;

        public DataTableItemsProvider<TItem>? Provider { get; set; }

        // Null while it loads and after it failed
        public DataTablePage<TItem>? FirstPage { get; set; }

        public bool HasMissedNews { get; set; }

        public int NewCount { get; set; }
    }
}
