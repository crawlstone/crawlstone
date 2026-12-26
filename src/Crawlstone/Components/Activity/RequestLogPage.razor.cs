using Crawlstone.Activity.Formats;
using Crawlstone.Common.Browser;
using Crawlstone.Common.Formats;
using Crawlstone.Common.LiveData;
using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Activity;
using Crawlstone.Engine.Infrastructure.Live;
using Crawlstone.Ui.DataDisplay.Code;
using Crawlstone.Ui.DataDisplay.Tables;
using Crawlstone.Ui.Forms.Filters;
using Crawlstone.Ui.Forms.Selects;
using Crawlstone.Ui.Foundations.Icons;
using Crawlstone.Ui.Overlays.Menus;
using Crawlstone.Ui.Overlays.Toasts;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Components.Activity;

/// <summary>The request log: filtered by the query string, paged by keyset, told of new requests live.</summary>
public sealed partial class RequestLogPage : IAsyncDisposable
{
    private const string DefaultRange = "7d";

    private static readonly IReadOnlyList<string> Ranges = ["1h", "24h", DefaultRange, "30d", "all"];

    private static readonly IReadOnlyList<string> Kinds = ["", .. Enum.GetNames<RequestKind>()];

    private static readonly IReadOnlyList<string> Outcomes = ["", .. Enum.GetNames<RequestOutcome>()];

    private readonly CancellationTokenSource _left = new();

    private LiveRows<RequestRecord> _rows = null!;

    private FilterAddress _address = null!;

    private ElementReference _tableBox;

    private RequestFilter _filter = new();

    private IReadOnlyList<LoggedKey> _keys = [];

    private RequestRecord? _selected;

    private RowArrows? _arrows;

    [Inject]
    private IRequestLogReader Log { get; set; } = null!;

    [Inject]
    private ILiveFeed Feed { get; set; } = null!;

    [Inject]
    private TimeProvider Time { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private ToastService Toasts { get; set; } = null!;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [SupplyParameterFromQuery]
    private string? Kind { get; set; }

    [SupplyParameterFromQuery]
    private string? Outcome { get; set; }

    [SupplyParameterFromQuery]
    private string? Host { get; set; }

    [SupplyParameterFromQuery]
    private bool? NoHost { get; set; }

    [SupplyParameterFromQuery]
    private string? Key { get; set; }

    [SupplyParameterFromQuery]
    private string? Error { get; set; }

    [SupplyParameterFromQuery(Name = "q")]
    private string? Search { get; set; }

    [SupplyParameterFromQuery]
    private string? Range { get; set; }

    private string RangeValue =>
        Range is { } range && Ranges.Contains(range)
            ? range
            : DefaultRange;

    private string? ErrorReason =>
        _filter.ErrorCode is { } code
            ? RequestWords.ReasonOf(code)
            : null;

    private IReadOnlyList<string> KeyValues => ["", .. _keys.Select(key => key.Id.ToString())];

    private IReadOnlyList<DropdownMenuEntry> Overflow =>
    [
        new DropdownMenuItem(
            "Copy request ID", IconName.Copy, OnSelect: EventCallback.Factory.Create(this, CopyIdAsync))
    ];

    protected override async Task OnInitializedAsync()
    {
        _address = new FilterAddress(Navigation, JS, Time);
        _rows = new LiveRows<RequestRecord>(Feed, Time, LiveTopics.Requests, InvokeAsync, StateHasChanged);
        ShowFiltered();

        try
        {
            _keys = await Log.ListKeysAsync(_left.Token);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The key filter stays away; the table says on its own that the log can't be read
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
                var shown = ShownRows.Of(page.Items, olderFollow: page.NextCursor is not null);
                return Log.CountUnshownAsync(filter, shown, atMost, ct);
            });
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        _arrows ??= new RowArrows(JS);
        await _arrows.WatchAsync(_tableBox);
    }

    private RequestFilter FilterOf() =>
        new()
        {
            Kind = ParseOf<RequestKind>(Kind),
            Outcome = ParseOf<RequestOutcome>(Outcome),
            Host = Host,
            WithoutHost = NoHost is true && string.IsNullOrEmpty(Host),
            KeyId = Guid.TryParse(Key, out var key) ? key : null,
            ErrorCode = Error,
            Search = Search,
            Window = WindowOf(RangeValue)
        };

    private async ValueTask<DataTablePage<RequestRecord>> LoadAsync(
        RequestFilter filter, DataTableRequest request, CancellationToken ct)
    {
        var slice = await Log.ListAsync(filter, request.Cursor, request.Count, ct);

        return new DataTablePage<RequestRecord>(slice.Records, slice.NextCursor);
    }

    private void Open(RequestRecord record) => _selected = record;

    private void OnSheetChanged(bool open)
    {
        if (!open) _selected = null;
    }

    private async Task CopyIdAsync()
    {
        if (_selected is not { } record) return;

        await using var clipboard = new ClipboardModule(JS);
        var copied = await clipboard.WriteTextAsync(record.Id.ToString());
        Toasts.Show(copied ? "Request ID copied" : "The request ID couldn't be copied");
    }

    private Task<bool> ShowAsync(string name, string? value) =>
        _address.SetAsync(name, name == "range" && value == DefaultRange ? null : value);

    private Task ClearAsync() => _address.ClearAsync("kind", "outcome", "host", "nohost", "key", "error", "q");

    private static TEnum? ParseOf<TEnum>(string? value)
        where TEnum : struct, Enum =>
        Enum.TryParse<TEnum>(value, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed)
            ? parsed
            : null;

    private static TimeSpan? WindowOf(string range) =>
        range switch
        {
            "1h" => TimeSpan.FromHours(1),
            "24h" => TimeSpan.FromHours(24),
            "30d" => TimeSpan.FromDays(30),
            "all" => null,
            _ => TimeSpan.FromDays(7)
        };

    private static string RangeLabel(string range) =>
        range switch
        {
            "1h" => "Last hour",
            "24h" => "Last 24 hours",
            "30d" => "Last 30 days",
            "all" => "All time",
            _ => "Last 7 days"
        };

    private static string KindLabel(string kind) =>
        ParseOf<RequestKind>(kind) is { } parsed
            ? parsed.Label
            : "All types";

    private static string OutcomeLabel(string outcome) =>
        ParseOf<RequestOutcome>(outcome) is { } parsed
            ? parsed.Label
            : "All results";

    private string KeyLabel(string id) =>
        _keys.FirstOrDefault(key => key.Id.ToString() == id)?.Name ?? "All keys";

    public async ValueTask DisposeAsync()
    {
        _rows?.Dispose();
        await _left.CancelAsync();
        if (_arrows is not null) await _arrows.DisposeAsync();
        if (_address is not null) await _address.DisposeAsync();
        _left.Dispose();
    }
}
