using System.Globalization;
using Crawlstone.Ui.Foundations.Icons;
using Crawlstone.Ui.Primitives.PartLists;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.JSInterop;

namespace Crawlstone.Ui.DataDisplay.Tables;

/// <summary>
/// A virtualized table under a sticky header, fed by <see cref="Items"/> or <see cref="ItemsProvider"/>.
/// It scrolls inside itself, so a long list needs a height from a class or a layout.
/// </summary>
public partial class DataTable<TItem> : IDisposable, IAsyncDisposable
{
    // Rows the loading state shows, about a short page's worth
    private const int SkeletonRows = 5;

    // Virtualize's first estimate, as --row-height and --row-height-compact; it measures the rendered rows after that
    private const float DefaultRowSize = 40;

    private const float CompactRowSize = 32;

    // A cache only appends, so an index always holds the same row and Virtualize never sees rows inserted above
    private static readonly IEqualityComparer<Row> SameIndex =
        EqualityComparer<Row>.Create((first, second) => first?.Index == second?.Index, row => row.Index);

    // Stands in a skeleton row's key, so it matches no item's
    private static readonly object PendingKey = new();

    private IReadOnlyList<TItem>? _rowsFrom;

    private List<Row>? _memoryRows;

    private KeysetPageCache<TItem>? _pages;

    private Virtualize<Row>? _virtualize;

    // The rows Virtualize asked for last, which are those on screen and its overscan
    private (int Start, int Count)? _shown;

    private ILiveRows<TItem>? _live;

    private ElementReference _box;

    private DataTableFocus? _focus;

    private DataTableItemsProvider<TItem>? _loadedProvider;

    private DataTableSort? _loadedSort;

    /// <summary>
    /// The table's <see cref="DataTableColumn{TItem}"/>s in markup order, <c>@if</c> and <c>@foreach</c> included.
    /// A column inside another component throws, since its place is unknown.
    /// </summary>
    [Parameter, EditorRequired]
    public RenderFragment? Columns { get; set; }

    /// <summary>
    /// What the rows are, for screen readers ("Letters", "API keys").
    /// </summary>
    [Parameter, EditorRequired]
    public string Label { get; set; } = "";

    /// <summary>
    /// All rows in memory, in the order shown, <c>null</c> while they load.
    /// The page sorts them on <see cref="SortChanged"/>.
    /// </summary>
    [Parameter]
    public IReadOnlyList<TItem>? Items { get; set; }

    /// <summary>
    /// Loads the rows page by page as the person scrolls, in the order of <see cref="Sort"/>.
    /// </summary>
    [Parameter]
    public DataTableItemsProvider<TItem>? ItemsProvider { get; set; }

    /// <summary>
    /// Keeps the rows of <see cref="ItemsProvider"/> up to date, for rows that change or grow while someone reads them.
    /// It is read when the rows load, so give both together.
    /// </summary>
    [Parameter]
    public ILiveRows<TItem>? Live { get; set; }

    /// <summary>
    /// A row's identity, such as an id, so its cells, menu and focus stay with it as rows move or change.
    /// Without it <see cref="Live"/>'s row id is the key, else the item itself, so a changed item gets new cells.
    /// </summary>
    [Parameter]
    public Func<TItem, object>? ItemKey { get; set; }

    /// <summary>
    /// How many rows the provider is asked for at once.
    /// </summary>
    [Parameter]
    public int PageSize { get; set; } = 50;

    [Parameter]
    public DataTableSort? Sort { get; set; }

    [Parameter]
    public EventCallback<DataTableSort?> SortChanged { get; set; }

    [Parameter]
    public DataTableDensity Density { get; set; } = DataTableDensity.Default;

    /// <summary>
    /// Shows skeleton rows while the page loads <see cref="Items"/>, as a first page does.
    /// </summary>
    [Parameter]
    public bool Loading { get; set; }

    /// <summary>
    /// What the table says without rows: an EmptyState with one sentence and one action.
    /// </summary>
    [Parameter]
    public RenderFragment? EmptyContent { get; set; }

    /// <summary>
    /// What the table says when the provider failed: what happened and what to do.
    /// </summary>
    [Parameter]
    public RenderFragment? ErrorContent { get; set; }

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    private DeclaredParts<DataTableColumn<TItem>> DeclaredColumns => field ??= new(nameof(Columns));

    // A page that has neither items nor a provider yet still loads: nobody knows whether there are rows
    private bool HasSource => Items is not null || ItemsProvider is not null;

    private bool IsLoading => Loading || !HasSource || _pages is { Count: 0, IsComplete: false, Failed: false };

    private bool IsFailed => _pages is { Failed: true };

    private bool IsEmpty =>
        ItemsProvider is null
            ? Items is { Count: 0 }
            : _pages is { Count: 0, IsComplete: true };

    private bool IsShowingRows => !IsLoading && !IsFailed && !IsEmpty;

    private float RowSize =>
        Density == DataTableDensity.Compact
            ? CompactRowSize
            : DefaultRowSize;

    private ItemsProviderDelegate<Row>? RowsProvider =>
        _pages is { } pages
            ? request => ProvideRowsAsync(pages, request)
            : null;

    // The header row counts, and a source still paging without a stated count has no known count yet (-1)
    private int? RowCount =>
        (IsLoading || IsFailed || IsEmpty, _memoryRows, _pages) switch
        {
            (true, _, _) => null,
            (false, { } rows, _) => rows.Count + 1,
            (false, null, { } pages) when pages.IsComplete || pages.TotalCount is not null => TotalOf(pages) + 1,
            _ => -1
        };

    /// <summary>
    /// Loads the provider's rows again from the first page; rows in memory have nothing to load.
    /// </summary>
    public async Task RefreshDataAsync()
    {
        if (ItemsProvider is not { } provider) return;

        // Called from outside the table's own events, so the table renders its loading state and its rows itself
        var loading = ReloadAsync(provider);
        StateHasChanged();

        await loading;
        StateHasChanged();
    }

    // The error state's button; its click renders the table on its own
    private async Task RetryAsync()
    {
        if (ItemsProvider is { } provider) await ReloadAsync(provider);
    }

    internal void Declare(DataTableColumn<TItem> column) => DeclaredColumns.Declare(column);

    protected override void OnParametersSet()
    {
        Watch(Live);
        if (ReferenceEquals(Items, _rowsFrom)) return;

        _rowsFrom = Items;
        _memoryRows = Items is null
            ? null
            : RowsOf(Items, start: 0);
    }

    protected override Task OnParametersSetAsync() => ReloadIfStaleAsync();

    // The box renders after the columns declared themselves, so not always by the first render
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_box.Context is null) return;

        _focus ??= new DataTableFocus(JS);
        await _focus.WatchAsync(_box);
    }

    // A new provider or order starts a new cache, so no page of the old order mixes into the new one
    private async Task ReloadIfStaleAsync()
    {
        if (ItemsProvider is not { } provider) return;
        if (provider == _loadedProvider && Sort == _loadedSort) return;

        await ReloadAsync(provider);
    }

    private async Task ReloadAsync(DataTableItemsProvider<TItem> provider)
    {
        var first = new DataTableRequest(Cursor: null, PageSize, Sort);

        _pages?.Dispose();
        _pages = Live is { Refresh: { } refresh } live
            ? new KeysetPageCache<TItem>(provider, first, refresh, () => live.Version)
            : new KeysetPageCache<TItem>(provider, first);
        _shown = null;
        _loadedProvider = provider;
        _loadedSort = Sort;

        // A newer reload disposes this cache, which ends its walk
        await _pages.EnsureAsync(start: 0, count: 1, CancellationToken.None);
    }

    // The rows Virtualize asks for come at once, loaded or as skeletons, so its view is never blank while pages load
    private ValueTask<ItemsProviderResult<Row>> ProvideRowsAsync(
        KeysetPageCache<TItem> pages, ItemsProviderRequest request)
    {
        var wasComplete = pages.IsComplete;
        var loading = pages.EnsureAsync(request.StartIndex, request.Count, request.CancellationToken);

        if (pages == _pages) Remember(pages, request.StartIndex, request.Count);
        if (loading.IsCompleted) RenderIfStateChanged(pages, wasComplete);
        else _ = RefreshWhenLoadedAsync(pages, loading);

        return ValueTask.FromResult(ResultFor(pages, request));
    }

    // Rows that come into view may have changed since they were loaded, and then get a refresh of their own
    private void Remember(KeysetPageCache<TItem> pages, int start, int count)
    {
        _shown = (start, count);
        if (_live is { } live && pages.StaleIds(start, count, live.Version).Count > 0) live.RequestRefresh();
    }

    private void Watch(ILiveRows<TItem>? live)
    {
        if (live == _live) return;
        if (_live is not null)
        {
            _live.RefreshShown = null;
            _live.GrowShown = null;
        }

        _live = live;
        if (live is null) return;

        live.RefreshShown = RefreshShownAsync;
        live.GrowShown = GrowShownAsync;
    }

    // Rows that joined at the end: the loaded ones stay where they are, and Virtualize asks for what is in view
    private async Task GrowShownAsync(int total)
    {
        if (_pages is not { } pages || !pages.Grow(total) || _virtualize is null) return;

        await _virtualize.RefreshDataAsync();
        StateHasChanged();
    }

    // Swaps the rows on screen for what they are now; rows off screen wait until someone scrolls to them
    private async Task RefreshShownAsync(CancellationToken cancellationToken)
    {
        if (_live is not { Refresh: { } refresh } live) return;
        if (_pages is not { } pages || _shown is not { } shown) return;

        var version = live.Version;
        var ids = pages.StaleIds(shown.Start, shown.Count, version);
        if (ids.Count == 0) return;

        var current = await refresh.ReadAsync(ids, cancellationToken);

        // A new filter, ShowNew or a retry started another cache meanwhile, or the reader left
        if (pages != _pages || cancellationToken.IsCancellationRequested) return;
        if (!pages.Update(ids, current, version) || _virtualize is null) return;

        await _virtualize.RefreshDataAsync();
        StateHasChanged();
    }

    // Once the cache fetched the pages, Virtualize asks again: its skeletons fill in, or the walk goes on a step
    private async Task RefreshWhenLoadedAsync(KeysetPageCache<TItem> pages, Task loading)
    {
        try
        {
            await loading;
        }
        catch (OperationCanceledException)
        {
            // Virtualize asked for other rows meanwhile, and that request refreshes once its own pages are in
            return;
        }

        await InvokeAsync(() => RefreshRowsAsync(pages));
    }

    // A reload or disposal that replaced the cache meanwhile leaves nothing to refresh
    private async Task RefreshRowsAsync(KeysetPageCache<TItem> pages)
    {
        if (pages != _pages || _virtualize is null) return;
        if (!pages.Failed) await _virtualize.RefreshDataAsync();

        // Virtualize shows a refresh only when its host renders, and the table's own markup reads the cache's state
        StateHasChanged();
    }

    // Virtualize renders only itself, but a failure shows the table's error state and the last page its row count
    private void RenderIfStateChanged(KeysetPageCache<TItem> pages, bool wasComplete)
    {
        if (pages.Failed || pages.IsComplete != wasComplete) StateHasChanged();
    }

    private ItemsProviderResult<Row> ResultFor(KeysetPageCache<TItem> pages, ItemsProviderRequest request)
    {
        var total = TotalOf(pages);
        var end = Math.Min(request.StartIndex + request.Count, total);
        var items = pages.Slice(request.StartIndex, request.Count);
        var loaded = RowsOf(items, request.StartIndex)
            .Select(row => row with { IsGone = pages.IsGone(row.Index) })
            .ToList();
        var pending = PendingRows(request.StartIndex + loaded.Count, end);

        return new ItemsProviderResult<Row>([.. loaded, .. pending], total);
    }

    // The source's count when it states one, else a page of skeletons past the loaded rows while pages remain
    private int TotalOf(KeysetPageCache<TItem> pages) =>
        (pages.IsComplete, pages.TotalCount) switch
        {
            (true, _) => pages.Count,
            (false, { } total) => Math.Max(total, pages.Count),
            _ => pages.Count + PageSize
        };

    // The new sort reloads before SortChanged lets a bound page render, so the page's render finds nothing stale
    private async Task SortByAsync(DataTableColumn<TItem> column)
    {
        Sort = NextSort(column);

        var reload = ReloadIfStaleAsync();
        await SortChanged.InvokeAsync(Sort);
        await reload;
    }

    // A first click sorts ascending, a second on the same column descending, and so on
    private DataTableSort NextSort(DataTableColumn<TItem> column)
    {
        var ascending = new DataTableSort(column.SortName, DataTableSortDirection.Ascending);
        var descending = new DataTableSort(column.SortName, DataTableSortDirection.Descending);

        return Sort == ascending
            ? descending
            : ascending;
    }

    private DataTableSortDirection? DirectionOf(DataTableColumn<TItem> column) =>
        Sort is { } sort && sort.Column == column.SortName
            ? sort.Direction
            : null;

    private string? AriaSortOf(DataTableColumn<TItem> column) =>
        DirectionOf(column) switch
        {
            DataTableSortDirection.Ascending => "ascending",
            DataTableSortDirection.Descending => "descending",
            _ => null
        };

    private IconName SortIconOf(DataTableColumn<TItem> column) =>
        DirectionOf(column) switch
        {
            DataTableSortDirection.Ascending => IconName.ArrowUp,
            DataTableSortDirection.Descending => IconName.ArrowDown,
            _ => IconName.ChevronsUpDown
        };

    private static string? WidthOf(DataTableColumn<TItem> column) =>
        column.Width is { } width
            ? $"width: {width.ToString(CultureInfo.InvariantCulture)}%"
            : null;

    // Equal keys are told apart by their order, as a key has to be the only one of its kind among the rows
    private List<Row> RowsOf(IEnumerable<TItem> items, int start)
    {
        var seen = new Dictionary<ValueTuple<object?>, int>();

        return
        [
            .. items.Select((item, offset) => new Row(start + offset, item, KeyOf(item, seen)))
        ];
    }

    private object KeyOf(TItem item, Dictionary<ValueTuple<object?>, int> seen)
    {
        var known = (ItemKey, Live?.Refresh) switch
        {
            ({ } keyOf, _) => keyOf(item),
            (_, { } refresh) => refresh.IdOf(item),
            _ => (object?)item
        };
        var key = new ValueTuple<object?>(known);
        var before = seen.GetValueOrDefault(key);
        seen[key] = before + 1;

        return (key.Item1, before);
    }

    private static IEnumerable<Row> PendingRows(int start, int end) =>
        Enumerable
            .Range(start, Math.Max(0, end - start))
            .Select(index => new Row(index, default!, (PendingKey, index), IsPending: true));

    // A page still loading finds no cache to refresh afterwards
    public void Dispose()
    {
        Watch(null);
        _pages?.Dispose();
        _pages = null;
    }

    public async ValueTask DisposeAsync()
    {
        Dispose();
        if (_focus is not null) await _focus.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    // A row and its place in the whole list, which aria-rowindex needs; a pending row still waits for its page
    private sealed record Row(int Index, TItem Item, object Key, bool IsPending = false, bool IsGone = false);
}
