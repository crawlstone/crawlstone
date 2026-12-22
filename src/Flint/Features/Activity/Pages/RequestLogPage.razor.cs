using System.Globalization;
using Flint.Components.Ui.DataDisplay;
using Flint.Components.Ui.Foundations;
using Flint.Components.Ui.Overlays;
using Flint.Components.Words;
using Flint.Infrastructure.Live;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Flint.Features.Activity.Pages;

/// <summary>The request log: filtered by the query string, paged by keyset, told of new requests live.</summary>
public sealed partial class RequestLogPage : IAsyncDisposable
{
    private const int MaxCounted = 100;

    private const string DefaultRange = "7d";

    private static readonly TimeSpan NewsInterval = TimeSpan.FromMilliseconds(500);

    private static readonly TimeSpan TypingPause = TimeSpan.FromMilliseconds(300);

    private static readonly IReadOnlyList<string> Ranges = ["1h", "24h", DefaultRange, "30d", "all"];

    private static readonly IReadOnlyList<string> Kinds = ["", .. Enum.GetNames<RequestKind>()];

    private static readonly IReadOnlyList<string> Outcomes = ["", .. Enum.GetNames<RequestOutcome>()];

    private readonly CancellationTokenSource _left = new();

    private DataTableItemsProvider<RequestRecord>? _provider;

    private DataTable<RequestRecord>? _table;

    private ElementReference _tableBox;

    private RequestFilter _filter = new();

    private IReadOnlyList<LoggedKey> _keys = [];

    private RequestRecord? _selected;

    private LiveRefresh? _live;

    private RowArrows? _arrows;

    private string? _hostText;

    private string? _searchText;

    // Where the rows shown begin; null while none are
    private DateTimeOffset? _newest;

    private int _newCount;

    [Inject]
    private IRequestLogReader Log { get; set; } = null!;

    [Inject]
    private ILiveFeed Feed { get; set; } = null!;

    [Inject]
    private TimeProvider Time { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [SupplyParameterFromQuery]
    private string? Kind { get; set; }

    [SupplyParameterFromQuery]
    private string? Outcome { get; set; }

    [SupplyParameterFromQuery]
    private string? Host { get; set; }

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

    private string NewLabel =>
        _newCount switch
        {
            1 => "Show 1 new request",
            < MaxCounted => $"Show {_newCount.ToString(CultureInfo.CurrentCulture)} new requests",
            _ => $"Show more than {MaxCounted - 1} new requests"
        };

    private IReadOnlyList<DropdownMenuEntry> Overflow =>
    [
        new DropdownMenuItem(
            "Copy request ID", IconName.Copy, OnSelect: EventCallback.Factory.Create(this, CopyIdAsync))
    ];

    protected override async Task OnInitializedAsync()
    {
        _live = new LiveRefresh(
            Feed, Time, NewsInterval, () => InvokeAsync(CountNewAsync), LiveTopics.Requests);

        try
        {
            _keys = await Log.ListKeysAsync(_left.Token);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The key filter stays away; the table says on its own that the log can't be read
        }
    }

    protected override void OnParametersSet()
    {
        var filter = FilterOf();
        if (_provider is not null && filter == _filter) return;

        _filter = filter;
        _hostText = Host;
        _searchText = Search;
        _newest = null;
        _newCount = 0;
        _provider = (request, ct) => LoadAsync(filter, request, ct);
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
            KeyId = Guid.TryParse(Key, out var key) ? key : null,
            ErrorCode = Error,
            Search = Search,
            Window = WindowOf(RangeValue)
        };

    private async ValueTask<DataTablePage<RequestRecord>> LoadAsync(
        RequestFilter filter, DataTableRequest request, CancellationToken ct)
    {
        var slice = await Log.ListAsync(filter, request.Cursor, request.Count, ct);
        if (request.Cursor is null && filter == _filter)
            _newest = slice.Records is [var first, ..] ? first.At : null;

        return new DataTablePage<RequestRecord>(slice.Records, slice.NextCursor);
    }

    // With rows on screen nothing moves until asked; an empty table has nothing to move
    private async Task CountNewAsync()
    {
        if (_newest is not { } newest)
        {
            await ShowNewAsync();
            StateHasChanged();
            return;
        }

        try
        {
            _newCount = await Log.CountSinceAsync(_filter, newest, MaxCounted, _left.Token);
            StateHasChanged();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Best effort, the next update counts again
        }
    }

    private async Task ShowNewAsync()
    {
        _newCount = 0;
        if (_table is not null) await _table.RefreshDataAsync();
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
        await clipboard.WriteTextAsync(record.Id.ToString());
    }

    private Task ShowAsync(string name, string? value)
    {
        var chosen = string.IsNullOrEmpty(value) || (name == "range" && value == DefaultRange)
            ? null
            : value;

        Navigation.NavigateTo(Navigation.GetUriWithQueryParameter(name, chosen), replace: true);
        return Task.CompletedTask;
    }

    // Waits for a pause in the typing, so a word costs one query
    private async Task TypeAsync(string name, string? value)
    {
        if (name == "host") _hostText = value;
        else _searchText = value;

        await Task.Delay(TypingPause, Time, _left.Token);
        var typed = name == "host" ? _hostText : _searchText;
        if (typed == value) await ShowAsync(name, value);
    }

    private Task ClearAsync()
    {
        var bare = Navigation.GetUriWithQueryParameters(new Dictionary<string, object?>
        {
            ["kind"] = null,
            ["outcome"] = null,
            ["host"] = null,
            ["key"] = null,
            ["error"] = null,
            ["q"] = null
        });

        Navigation.NavigateTo(bare, replace: true);
        return Task.CompletedTask;
    }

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
        _live?.Dispose();
        await _left.CancelAsync();
        if (_arrows is not null) await _arrows.DisposeAsync();
        _left.Dispose();
    }
}
