using System.Globalization;
using Crawlstone.Common.Browser;
using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Proxies;
using Crawlstone.Engine.Features.Proxies.Checking;
using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Live;
using Crawlstone.Proxies.Formats;
using Crawlstone.Proxies.ValueObjects;
using Crawlstone.Ui.Forms.Filters;
using Crawlstone.Ui.Foundations.Icons;
using Crawlstone.Ui.Overlays.Menus;
using Crawlstone.Ui.Overlays.Toasts;
using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;

namespace Crawlstone.Components.Proxies;

/// <summary>The proxies: filtered by the query string, kept up to date while they are tested and used.</summary>
public sealed partial class ProxiesPage : IAsyncDisposable
{
    // Thousands of tests end one after the other, so the list is read once a second at most
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(1);

    private static readonly IReadOnlyList<string> StatusValues = ["", .. Enum.GetNames<ProxyStatus>()];

    // By the numbers in them, so proxy 9 stands before proxy 10
    private static readonly StringComparer ByName =
        StringComparer.Create(CultureInfo.InvariantCulture, CompareOptions.NumericOrdering);

    private readonly CancellationTokenSource _left = new();

    private readonly HashSet<Guid> _testing = [];

    // Each on its own, so another proxy can be removed meanwhile
    private readonly HashSet<Guid> _beingRemoved = [];

    private LiveRefresh _live = null!;

    private FilterAddress _address = null!;

    private RowArrows? _arrows;

    private ProxiesScript? _script;

    private ElementReference _filterBox;

    private ElementReference _tableBox;

    private IReadOnlyList<ProxyState>? _states;

    private IReadOnlyList<ProxyState> _shown = [];

    private bool _failed;

    private bool _editorOpen;

    private bool _importOpen;

    private ProxyState? _edited;

    private ProxyState? _removing;

    [Inject]
    private IProxyAdministration Proxies { get; set; } = null!;

    [Inject]
    private ILiveFeed Feed { get; set; } = null!;

    [Inject]
    private TimeProvider Time { get; set; } = null!;

    [Inject]
    private IOptionsMonitor<ProxiesOptions> Options { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private ToastService Toasts { get; set; } = null!;

    [Inject]
    private ILogger<ProxiesPage> Logger { get; set; } = null!;

    [CascadingParameter]
    private Task<AuthenticationState> Authentication { get; set; } = null!;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [SupplyParameterFromQuery(Name = "q")]
    private string? Search { get; set; }

    [SupplyParameterFromQuery]
    private string? State { get; set; }

    private bool IsSwitchedOff => Options.CurrentValue.Use is ProxyPolicy.Never;

    private ProxyStatus? Filtered =>
        Enum.TryParse<ProxyStatus>(State, ignoreCase: true, out var status) && Enum.IsDefined(status)
            ? status
            : null;

    // As the list has it now, so a test run from the sheet shows there; a removed one stays as it was
    private ProxyState? CurrentlyEdited => ListedEdited ?? _edited;

    private bool IsEditedRemoved => _edited is not null && _states is not null && ListedEdited is null;

    private ProxyState? ListedEdited => _states?.FirstOrDefault(state => state.Proxy.Id == _edited?.Proxy.Id);

    // What there is to wait for after an import
    private string? Summary
    {
        get
        {
            if (_states is not { Count: > 0 } states) return null;

            var untested = states.Count(state => ProxyWords.StatusOf(state) is ProxyStatus.NotTested);

            return untested == 0
                ? null
                : $"{untested:N0} of {states.Count:N0} not tested yet";
        }
    }

    protected override async Task OnInitializedAsync()
    {
        _address = new FilterAddress(Navigation, JS, Time);
        _live = new LiveRefresh(
            Feed, Time, RefreshInterval, ct => InvokeAsync(() => LoadAsync(ct)), ProxyTopics.Proxies);

        await ReloadAsync();
    }

    protected override void OnParametersSet() => ApplyFilters();

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_states is not { Count: > 0 } || _failed) return;

        _arrows ??= new RowArrows(JS);
        await _arrows.WatchAsync(_tableBox);
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        _states = await Proxies.ListAsync(cancellationToken);
        _failed = false;
        ApplyFilters();
        StateHasChanged();
    }

    private async Task ReloadAsync()
    {
        try
        {
            await LoadAsync(_left.Token);
        }
        catch (Exception) when (_left.IsCancellationRequested)
        {
            // Nobody looks at the list any more
        }
        catch (Exception exception)
        {
            Note("The proxies weren't loaded", exception);
            _failed = true;
        }
    }

    private Task RetryAsync()
    {
        _failed = false;
        _states = null;
        return ReloadAsync();
    }

    private void ApplyFilters()
    {
        var search = Search?.Trim();
        var status = Filtered;

        _shown =
        [
            .. (_states ?? [])
                .OrderBy(state => state.Proxy.Name, ByName)
                .Where(state => status is null || ProxyWords.StatusOf(state) == status)
                .Where(state => string.IsNullOrEmpty(search) || Matches(state.Proxy, search))
        ];
    }

    private static bool Matches(ProxyEndpoint proxy, string search) =>
        proxy.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
        || proxy.Address.Contains(search, StringComparison.OrdinalIgnoreCase)
        || string.Equals(proxy.Country, search, StringComparison.OrdinalIgnoreCase);

    private static string StatusLabel(string value) =>
        Enum.TryParse<ProxyStatus>(value, out var status)
            ? ProxyWords.LabelOf(status)
            : "All states";

    private static string? ReasonOf(ProxyState state) =>
        ProxyWords.StatusOf(state) is ProxyStatus.Failing or ProxyStatus.Resting
            ? state.Health?.LastError
            : null;

    private IReadOnlyList<DropdownMenuEntry> ActionsOf(ProxyState state) =>
    [
        new DropdownMenuItem("Edit", IconName.Pencil, OnSelect: Callback(() => OpenEdit(state))),
        new DropdownMenuItem(
            "Test", IconName.Activity, Disabled: _testing.Contains(state.Proxy.Id),
            OnSelect: Callback(() => TestAsync(state))),
        state.Proxy.Enabled
            ? new DropdownMenuItem("Disable", IconName.Pause, OnSelect: Callback(() => SwitchAsync(state)))
            : new DropdownMenuItem("Enable", IconName.Play, OnSelect: Callback(() => SwitchAsync(state))),
        new DropdownMenuItem(
            "Remove", IconName.Trash, Destructive: true, OnSelect: Callback(() => _removing = state))
    ];

    private EventCallback Callback(Action action) => EventCallback.Factory.Create(this, action);

    private EventCallback Callback(Func<Task> action) => EventCallback.Factory.Create(this, action);

    private void OpenAdd()
    {
        _edited = null;
        _editorOpen = true;
    }

    private void OpenEdit(ProxyState state)
    {
        _edited = state;
        _editorOpen = true;
    }

    private void CloseEditor() => _editorOpen = false;

    private void OpenImport() => _importOpen = true;

    private void CloseImport() => _importOpen = false;

    private async Task TestAsync(ProxyState state)
    {
        var id = state.Proxy.Id;
        if (!_testing.Add(id)) return;

        try
        {
            var test = await Proxies.TestAsync(id, _left.Token);
            var tone = test.Outcome is ProxyTestOutcome.Passed ? Tone.Success : Tone.Warning;
            var title = test.Outcome switch
            {
                ProxyTestOutcome.Passed => "The proxy passed its test",
                ProxyTestOutcome.Unknown => "The test couldn't tell",
                _ => "The proxy failed its test"
            };

            Toasts.Show(title, $"{state.Proxy.Name}: {test.Message}", tone);
        }
        catch (CrawlstoneException exception)
        {
            Toasts.Show("The proxy wasn't tested", exception.Message, Tone.Warning);
        }
        catch (Exception) when (_left.IsCancellationRequested)
        {
            // Nobody waits for the test any more
        }
        catch (Exception exception)
        {
            Tell("The proxy wasn't tested", exception);
        }
        finally
        {
            _testing.Remove(id);
        }

        await ReloadAsync();
    }

    private async Task SwitchAsync(ProxyState state)
    {
        var enable = !state.Proxy.Enabled;

        await ChangeAsync(
            enable ? "The proxy wasn't enabled" : "The proxy wasn't disabled",
            async by =>
            {
                if (enable)
                    await Proxies.EnableAsync(state.Proxy.Id, by, _left.Token);
                else
                    await Proxies.DisableAsync(state.Proxy.Id, by, _left.Token);
            });
    }

    private void OnRemoveChanged(bool open)
    {
        if (!open) _removing = null;
    }

    private async Task RemoveAsync()
    {
        if (_removing is not { } state || !_beingRemoved.Add(state.Proxy.Id)) return;

        try
        {
            await ChangeAsync("The proxy wasn't removed", by => Proxies.RemoveAsync(state.Proxy.Id, by, _left.Token));
        }
        finally
        {
            _beingRemoved.Remove(state.Proxy.Id);
        }

        // Another proxy's question may be open by now
        if (_removing?.Proxy.Id == state.Proxy.Id) _removing = null;
    }

    private async Task ChangeAsync(string failure, Func<Caller, Task> change)
    {
        try
        {
            var authentication = await Authentication;
            await change(authentication.User.Caller);
        }
        catch (CrawlstoneException exception)
        {
            Toasts.Show(failure, exception.Message, Tone.Warning);
        }
        catch (Exception exception)
        {
            // Also to whoever has left, which ends a change under way
            Tell(failure, exception);
        }

        await ReloadAsync();
    }

    private void Tell(string failure, Exception exception)
    {
        Note(failure, exception);
        Toasts.Show(failure, "Try again in a moment.", Tone.Warning);
    }

    // The type alone: a message could quote an address or a login
    private void Note(string failure, Exception exception) =>
        Logger.LogWarning("{Failure}: {Error}", failure, exception.GetType().Name);

    private Task<bool> ShowAsync(string name, string? value) => _address.SetAsync(name, value);

    // The focus goes from the button, which leaves, to the search field: after the clear, or that undoes what is typed
    private async Task ClearFiltersAsync()
    {
        var cleared = _address.ClearAsync("q", "state");

        _script ??= new ProxiesScript(JS);
        await _script.FocusSearchAsync(_filterBox);
        await cleared;
    }

    public async ValueTask DisposeAsync()
    {
        _live?.Dispose();
        await _left.CancelAsync();
        if (_arrows is not null) await _arrows.DisposeAsync();
        if (_address is not null) await _address.DisposeAsync();
        if (_script is not null) await _script.DisposeAsync();
        _left.Dispose();
    }
}
