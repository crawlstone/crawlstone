using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Audit;
using Crawlstone.Ui.Forms.Filters;
using Crawlstone.Ui.Primitives.Focus;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Features.Audit.Pages;

/// <summary>Who changed what, grouped by day, filtered by the query string and paged by keyset.</summary>
public sealed partial class AuditLogPage : IAsyncDisposable
{
    private const int PageSize = 50;

    private const string AllTime = "all";

    private static readonly IReadOnlyList<string> Ranges = ["24h", "7d", "30d", AllTime];

    // Cancelled when a filter changes, so a slow answer never fills the list of another
    private CancellationTokenSource _loading = new();

    private FilterAddress _address = null!;

    private List<AuditEntry>? _entries;

    private IReadOnlyList<string> _actors = [];

    private AuditFilter? _filter;

    private string? _shownFor;

    private bool _failed;

    private bool _hasOlder;

    private bool _loadingOlder;

    private ElementReference _content;

    private readonly Dictionary<Guid, ElementReference> _rows = [];

    // The entry the keyboard goes to once the next render shows it
    private Guid? _focus;

    [Inject]
    private IAuditReader Log { get; set; } = null!;

    [Inject]
    private TimeProvider Time { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [Inject]
    private ILogger<AuditLogPage> Logger { get; set; } = null!;

    // The browser's zone, null until it told
    [CascadingParameter]
    private TimeZoneInfo? Zone { get; set; }

    [SupplyParameterFromQuery]
    private string? Actor { get; set; }

    [SupplyParameterFromQuery]
    private string? Area { get; set; }

    [SupplyParameterFromQuery]
    private string? Range { get; set; }

    private string RangeValue =>
        Range is { } range && Ranges.Contains(range)
            ? range
            : AllTime;

    // An area the log doesn't have, from an old or mistyped link, filters nothing
    private string? ChosenArea =>
        Log.Areas.Contains(Area)
            ? Area
            : null;

    private bool IsNarrowed => !string.IsNullOrEmpty(Actor) || ChosenArea is not null || RangeValue != AllTime;

    private IReadOnlyList<string> AreaValues => ["", .. Log.Areas];

    // The one of a link is offered even when the list is capped or not read yet
    private IReadOnlyList<string> ActorValues =>
    [
        "",
        .. string.IsNullOrEmpty(Actor) || _actors.Contains(Actor)
            ? _actors
            : [Actor, .. _actors]
    ];

    private DateOnly Today => DayOf(Time.GetUtcNow());

    private IEnumerable<IGrouping<DateOnly, AuditEntry>> Days => _entries!.GroupBy(entry => DayOf(entry.At));

    protected override void OnInitialized() => _address = new FilterAddress(Navigation, JS, Time);

    protected override Task OnParametersSetAsync()
    {
        var wanted = $"{Actor}\n{ChosenArea}\n{RangeValue}";
        if (wanted == _shownFor) return Task.CompletedTask;

        _shownFor = wanted;

        return ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        await StartOverAsync();

        // Each shows as it comes: neither waits for the other, nor fails with it
        var token = _loading.Token;
        await Task.WhenAll(LoadEntriesAsync(token), LoadActorsAsync(token));
    }

    private async Task StartOverAsync()
    {
        await _loading.CancelAsync();
        _loading.Dispose();
        _loading = new CancellationTokenSource();

        _filter = new AuditFilter
        {
            Actor = NullIfEmpty(Actor),
            Area = ChosenArea,
            From = StartOf(RangeValue)
        };
        _entries = null;
        _failed = false;
        _hasOlder = false;
        _loadingOlder = false;
    }

    private async Task LoadEntriesAsync(CancellationToken token)
    {
        try
        {
            var page = await Log.ListAsync(_filter!, null, PageSize, token);
            if (token.IsCancellationRequested) return;

            _entries = [.. page];
            _hasOlder = page.Count == PageSize;
        }
        catch (Exception) when (token.IsCancellationRequested)
        {
            // Another filter took over
        }
        catch (Exception)
        {
            _failed = true;
        }

        StateHasChanged();
    }

    // Without the names the filter still offers everyone and the one it has
    private async Task LoadActorsAsync(CancellationToken token)
    {
        try
        {
            var actors = await Log.ListActorsAsync(token);
            if (token.IsCancellationRequested) return;

            _actors = actors;
            StateHasChanged();
        }
        catch (Exception exception) when (!token.IsCancellationRequested)
        {
            Logger.LogWarning("The names in the audit log couldn't be read: {Error}", exception.GetType().Name);
        }
        catch (Exception)
        {
            // Another filter took over
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focus is not { } entry) return;

        _focus = null;
        await _rows[entry].FocusIfRenderedAsync();
    }

    // The button goes away with the next render, so the focus moves to what holds the content before that
    private async Task RetryAsync()
    {
        await _content.FocusIfRenderedAsync();
        await ReloadAsync();
    }

    private async Task LoadOlderAsync()
    {
        if (_entries is not [.., var last]) return;

        var token = _loading.Token;
        _loadingOlder = true;
        _failed = false;

        try
        {
            var page = await Log.ListAsync(_filter!, last, PageSize, token);
            if (token.IsCancellationRequested) return;

            _entries.AddRange(page);
            _hasOlder = page.Count == PageSize;

            // The button goes away, so the first entry that came takes the focus, else the last one
            if (!_hasOlder) _focus = page is [var first, ..] ? first.Id : last.Id;
        }
        catch (Exception) when (token.IsCancellationRequested)
        {
            return;
        }
        catch (Exception)
        {
            _failed = true;
        }

        _loadingOlder = false;
    }

    private DateTimeOffset? StartOf(string range) =>
        range switch
        {
            "24h" => Time.GetUtcNow() - TimeSpan.FromHours(24),
            "7d" => Time.GetUtcNow() - TimeSpan.FromDays(7),
            "30d" => Time.GetUtcNow() - TimeSpan.FromDays(30),
            _ => null
        };

    private DateOnly DayOf(DateTimeOffset at) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, Zone ?? TimeZoneInfo.Utc).DateTime);

    private Task ShowAsync(string name, string? value) =>
        _address.SetAsync(name, name == "range" && value == AllTime ? null : value);

    private Task ClearAsync() => _address.ClearAsync("actor", "area", "range");

    private static string RangeLabel(string range) =>
        range switch
        {
            "24h" => "Last 24 hours",
            "7d" => "Last 7 days",
            "30d" => "Last 30 days",
            _ => "All time"
        };

    private static string? NullIfEmpty(string? value) =>
        string.IsNullOrEmpty(value)
            ? null
            : value;

    public async ValueTask DisposeAsync()
    {
        await _loading.CancelAsync();
        _loading.Dispose();
        if (_address is not null) await _address.DisposeAsync();
    }
}
