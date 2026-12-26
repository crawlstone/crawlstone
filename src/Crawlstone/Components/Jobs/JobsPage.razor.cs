using System.Globalization;
using Crawlstone.Common.Browser;
using Crawlstone.Common.Formats;
using Crawlstone.Common.LiveData;
using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Jobs.Views;
using Crawlstone.Engine.Infrastructure.Live;
using Crawlstone.Jobs.Formats;
using Crawlstone.Ui.DataDisplay.Tables;
using Crawlstone.Ui.Forms.Filters;
using Crawlstone.Ui.Forms.Selects;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Components.Jobs;

/// <summary>The crawls and batch scrapes, filtered by the query string and told of new ones live.</summary>
public sealed partial class JobsPage : IAsyncDisposable
{
    private static readonly IReadOnlyList<string> Statuses = ["", .. Enum.GetNames<JobStatus>()];

    private static readonly IReadOnlyList<string> Kinds = ["", .. Enum.GetNames<JobKind>()];

    private readonly CancellationTokenSource _left = new();

    private LiveRows<JobRow> _rows = null!;

    private FilterAddress _address = null!;

    private ElementReference _tableBox;

    private JobRowFilter _filter = new();

    private IReadOnlyList<JobKey> _keys = [];

    private RowArrows? _arrows;

    [Inject]
    private IJobList Jobs { get; set; } = null!;

    [Inject]
    private ILiveFeed Feed { get; set; } = null!;

    [Inject]
    private TimeProvider Time { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [SupplyParameterFromQuery]
    private string? Status { get; set; }

    [SupplyParameterFromQuery]
    private string? Kind { get; set; }

    [SupplyParameterFromQuery]
    private string? Key { get; set; }

    // The key of the address stands among them even when there is none of it, or the filter would show nothing
    private IReadOnlyList<string> KeyValues
    {
        get
        {
            List<string> values = ["", .. _keys.Select(key => key.Id.ToString())];
            if (_filter.KeyId?.ToString() is { } chosen && !values.Contains(chosen)) values.Add(chosen);

            return values;
        }
    }

    protected override async Task OnInitializedAsync()
    {
        _address = new FilterAddress(Navigation, JS, Time);
        _rows = new LiveRows<JobRow>(
            Feed, Time, LiveTopics.Jobs, InvokeAsync, StateHasChanged,
            new RowRefresh<JobRow>(job => job.Id, Jobs.ReadAsync));
        ShowFiltered();

        try
        {
            _keys = await Jobs.ListKeysAsync(_left.Token);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The key filter stays away; the table says on its own that the jobs can't be read
        }
    }

    protected override void OnParametersSet() => ShowFiltered();

    // The first time before the keys are read, so the rows don't wait for them
    private void ShowFiltered()
    {
        var filter = FilterOf();
        if (_rows.Provider is not null && filter == _filter) return;

        _filter = filter;
        _rows.Show(
            (request, ct) => LoadAsync(filter, request, ct),
            (page, atMost, ct) =>
            {
                var shown = ShownJobs.Of(page.Items, olderFollow: page.NextCursor is not null);
                return Jobs.CountUnshownAsync(filter, shown, atMost, ct);
            });
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        _arrows ??= new RowArrows(JS);
        await _arrows.WatchAsync(_tableBox);
    }

    private JobRowFilter FilterOf() =>
        new(
            Status: ParseOf<JobStatus>(Status),
            Kind: ParseOf<JobKind>(Kind),
            KeyId: Guid.TryParse(Key, out var key) ? key : null);

    private async ValueTask<DataTablePage<JobRow>> LoadAsync(
        JobRowFilter filter, DataTableRequest request, CancellationToken ct)
    {
        var slice = await Jobs.ListAsync(filter, request.Cursor, request.Count, ct);

        return new DataTablePage<JobRow>(slice.Rows, slice.NextCursor, slice.Total);
    }

    private Task ShowAsync(string name, string? value) => _address.SetAsync(name, value);

    private Task ClearAsync() => _address.ClearAsync("status", "kind", "key");

    private static TEnum? ParseOf<TEnum>(string? value)
        where TEnum : struct, Enum =>
        Enum.TryParse<TEnum>(value, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed)
            ? parsed
            : null;

    private static string NameOf(JobRow job) => JobWords.NameOf(job.Kind, job.Url, job.Host);

    // What the name of the job is the address of
    private static string StartOf(JobKind kind) =>
        kind is JobKind.Crawl
            ? "start page"
            : "first page";

    private bool IsExpired(JobRow job) => job.ExpiresAt <= Time.GetUtcNow();

    private static string Number(int number) => number.ToString("N0", CultureInfo.CurrentCulture);

    private static string ProgressOf(JobRow job) => $"{Number(job.Done)} of {Number(job.Total)}";

    private static string StatusLabel(string status) =>
        ParseOf<JobStatus>(status) is { } parsed
            ? parsed.Label
            : "All statuses";

    private static string KindLabel(string kind) =>
        ParseOf<JobKind>(kind) is { } parsed
            ? parsed.Label
            : "All types";

    private string KeyLabel(string id) =>
        id.Length == 0
            ? "All keys"
            : _keys.FirstOrDefault(key => key.Id.ToString() == id)?.Name ?? "Unknown key";

    public async ValueTask DisposeAsync()
    {
        _rows?.Dispose();
        await _left.CancelAsync();
        if (_arrows is not null) await _arrows.DisposeAsync();
        if (_address is not null) await _address.DisposeAsync();
        _left.Dispose();
    }
}
