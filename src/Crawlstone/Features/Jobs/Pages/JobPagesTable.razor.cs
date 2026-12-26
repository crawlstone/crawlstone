using System.Globalization;
using Crawlstone.Common.Browser;
using Crawlstone.Common.Formats;
using Crawlstone.Common.LiveData;
using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Jobs.Views;
using Crawlstone.Engine.Infrastructure.Live;
using Crawlstone.Ui.DataDisplay.Tables;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Features.Jobs.Pages;

/// <summary>The pages of one job, a part at a time, with news counted rather than moved under the reader.</summary>
public sealed partial class JobPagesTable : IAsyncDisposable
{
    private static readonly IReadOnlyList<string> States =
        ["", .. Enum.GetValues<JobPageState>().Select(ValueOf)];

    private LiveRows<JobPageRow> _rows = null!;

    private ElementReference _tableBox;

    private RowArrows? _arrows;

    private JobPageState? _shownState;

    // The last ordinal once the reader got past the first page to the end
    private int? _readEnd;

    [Inject]
    private IJobDetail Detail { get; set; } = null!;

    [Inject]
    private ILiveFeed Feed { get; set; } = null!;

    [Inject]
    private TimeProvider Time { get; set; } = null!;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    /// <summary>The job, which never changes: a page shows another job with a table of its own.</summary>
    [Parameter, EditorRequired]
    public Guid JobId { get; set; }

    [Parameter]
    public JobPageState? State { get; set; }

    [Parameter]
    public bool IsRunning { get; set; }

    /// <summary>The job's site, whose pages are named by their path: the start of an address says nothing.</summary>
    [Parameter]
    public string? Host { get; set; }

    [Parameter]
    public EventCallback<JobPageState?> StateChosen { get; set; }

    [Parameter]
    public EventCallback<JobPageRow> OnOpen { get; set; }

    private string StateValue => State is { } state ? ValueOf(state) : "";

    protected override void OnInitialized()
    {
        _rows = new LiveRows<JobPageRow>(
            Feed, Time, LiveTopics.Job(JobId), InvokeAsync, StateHasChanged,
            new RowRefresh<JobPageRow>(row => row.Id, (ids, ct) => Detail.ReadPagesAsync(JobId, ids, ct)));
        ShowState();
    }

    protected override void OnParametersSet()
    {
        if (State != _shownState) ShowState();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        _arrows ??= new RowArrows(JS);
        await _arrows.WatchAsync(_tableBox);
    }

    private void ShowState()
    {
        var state = State;
        _shownState = state;

        // All pages are in order of discovery, so a new one comes last; into a state they can come anywhere
        if (state is null)
        {
            _rows.ShowGrowing(
                (request, ct) => LoadAsync(state, request, ct), ct => Detail.CountPagesAsync(JobId, ct));
            return;
        }

        _rows.Show(
            (request, ct) => LoadAsync(state, request, ct),
            (page, atMost, ct) => Detail.CountUnshownPagesAsync(JobId, state, ShownOf(page), atMost, ct));
    }

    private async ValueTask<DataTablePage<JobPageRow>> LoadAsync(
        JobPageState? state, DataTableRequest request, CancellationToken ct)
    {
        if (request.Cursor is null) _readEnd = null;

        var after = OrdinalOf(request.Cursor);
        var slice = await Detail.ListPagesAsync(JobId, state, after, request.Count, ct);
        if (request.Cursor is not null && slice.Next is null)
            _readEnd = slice.Pages is [.., var last] ? last.Ordinal : after;

        var end = slice.Pages is [.., var tail] ? tail.Ordinal.ToString(CultureInfo.InvariantCulture) : null;

        return new DataTablePage<JobPageRow>(
            slice.Pages, slice.Next?.ToString(CultureInfo.InvariantCulture), slice.Total, end);
    }

    private ShownPages ShownOf(DataTablePage<JobPageRow> first) =>
        new([.. first.Items.Select(row => row.Id)], OrdinalOf(first.NextCursor), _readEnd);

    private Task ChooseAsync(string value) =>
        StateChosen.InvokeAsync(
            Enum.TryParse<JobPageState>(value, ignoreCase: true, out var state) ? state : null);

    private string AddressOf(Uri url) =>
        url.IdnHost == Host
            ? url.PathAndQuery
            : url.AbsoluteUri;

    private static int? OrdinalOf(string? cursor) =>
        cursor is null ? null : int.Parse(cursor, CultureInfo.InvariantCulture);

    private static string ValueOf(JobPageState state) => state.ToString().ToLowerInvariant();

    private static string StateLabel(string value) =>
        Enum.TryParse<JobPageState>(value, ignoreCase: true, out var state)
            ? state.Label
            : "All pages";

    private static string EmptyFor(JobPageState state) =>
        state switch
        {
            JobPageState.Pending => "No page is waiting.",
            JobPageState.Dispatched => "No page is being fetched.",
            JobPageState.Completed => "No page is done.",
            JobPageState.Failed => "No page has failed.",
            JobPageState.Skipped => "No page was skipped.",
            _ => "No page was left unfetched."
        };

    public async ValueTask DisposeAsync()
    {
        _rows?.Dispose();
        if (_arrows is not null) await _arrows.DisposeAsync();
    }
}
