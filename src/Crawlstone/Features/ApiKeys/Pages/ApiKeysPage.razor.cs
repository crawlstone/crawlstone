using Crawlstone.Components.Secrets;
using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Live;
using Crawlstone.Ui.Forms.Filters;
using Crawlstone.Ui.Foundations.Buttons;
using Crawlstone.Ui.Foundations.Icons;
using Crawlstone.Ui.Overlays.Menus;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;

namespace Crawlstone.Features.ApiKeys.Pages;

/// <summary>
/// The keys and what can be done with them. A change, whoever makes it on this instance, shows without a reload, and
/// requests bring the last use up to date, without touching what an open dialog holds.
/// </summary>
public sealed partial class ApiKeysPage : IAsyncDisposable
{
    private static readonly TimeSpan ChangeInterval = TimeSpan.FromMilliseconds(200);

    // The last use is written every ten seconds, so a shorter wait would find nothing new
    private static readonly TimeSpan UseInterval = ApiKeyUsageWriter.Interval;

    private readonly CancellationTokenSource _left = new();

    private readonly List<LiveRefresh> _live = [];

    private FilterAddress _address = null!;

    private Button? _issueButton;

    private Button? _retryButton;

    private IReadOnlyList<ApiKeyOverview>? _keys;

    private Caller? _by;

    private PageDialog? _dialog;

    private KeyDialogBase? _current;

    private bool _failed;

    private bool _isAsked;

    private bool _isRetried;

    private bool _hasChanged;

    private int _opened;

    private int _loads;

    [Inject]
    private ApiKeyAdministration Keys { get; set; } = null!;

    [Inject]
    private ILiveFeed Feed { get; set; } = null!;

    [Inject]
    private TimeProvider Time { get; set; } = null!;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private IOptionsMonitor<LimitsOptions> Limits { get; set; } = null!;

    [CascadingParameter]
    private Task<AuthenticationState> Authentication { get; set; } = null!;

    /// <summary>`issue` opens the dialog for a new key, which the command palette asks for.</summary>
    [SupplyParameterFromQuery]
    private string? Action { get; set; }

    private DateTimeOffset Now => Time.GetUtcNow();

    private int DefaultLimit => Limits.CurrentValue.RequestsPerMinute;

    // Keys that work first, the newest first among each, as the list comes
    private IEnumerable<ApiKeyOverview> Ordered => _keys!.OrderBy(overview => !overview.Key.IsActiveAt(Now));

    // From the dialog's opening on: over a slow line a reload can overtake what only a running change would turn on
    private bool MakesKey => _dialog?.Action is KeyAction.Issue or KeyAction.Rotate;

    protected override async Task OnInitializedAsync()
    {
        _address = new FilterAddress(Navigation, JS, Time);
        _live.Add(Follow(ApiKeyAdministration.LiveTopic, ChangeInterval));
        _live.Add(Follow(LiveTopics.Requests, UseInterval));

        var authentication = await Authentication;
        _by = authentication.User.Caller;

        await LoadFirstAsync();
    }

    protected override void OnParametersSet()
    {
        if (Action != "issue") return;

        _isAsked = true;
        OpenDialog(KeyAction.Issue);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await FocusAfterRetryAsync();
        await DropActionAsync();
    }

    // Taken out of the address once used, so the palette can ask again. Not before: the first render comes earlier
    private async Task DropActionAsync()
    {
        if (!_isAsked) return;

        _isAsked = false;
        await _address.ClearAsync("action");
    }

    // The button that was pressed is gone, so focus goes to its successor, or to the page's action once the keys show
    private async Task FocusAfterRetryAsync()
    {
        if (!_isRetried) return;

        _isRetried = false;
        var next = _failed
            ? _retryButton
            : _issueButton;
        if (next is not null) await next.FocusAsync();
    }

    private LiveRefresh Follow(string topic, TimeSpan interval) =>
        new(Feed, Time, interval, ct => InvokeAsync(() => ReloadAsync(ct)), topic);

    private async Task LoadFirstAsync()
    {
        _failed = false;

        try
        {
            await ReloadAsync(_left.Token);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _failed = true;
        }
    }

    private async Task RetryAsync()
    {
        await LoadFirstAsync();
        _isRetried = true;
    }

    // A list that was asked for later wins, whichever answers first
    private async Task ReloadAsync(CancellationToken cancellationToken)
    {
        var load = ++_loads;
        var keys = await Keys.ListAsync(cancellationToken);
        if (load != _loads) return;

        _keys = keys;
        _failed = false;
        StateHasChanged();
    }

    // For a dialog that was refused, which goes on beside the list there is when no newer one comes
    private async Task CatchUpAsync()
    {
        try
        {
            await ReloadAsync(_left.Token);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The next change brings another one
        }
    }

    private async Task ChangedAsync()
    {
        _hasChanged = true;
        await LoadFirstAsync();
    }

    private IReadOnlyList<DropdownMenuEntry> ActionsFor(ApiKey key)
    {
        var rename = Entry("Rename", IconName.Pencil, KeyAction.Rename, key);
        var limit = Entry("Change limit", IconName.SlidersHorizontal, KeyAction.Limit, key);
        var rotate = Entry("Rotate key", IconName.RotateCcw, KeyAction.Rotate, key) with
        {
            Disabled = !key.IsActiveAt(Now)
        };
        var revoke = Entry("Revoke key", IconName.Trash, KeyAction.Revoke, key) with
        {
            Destructive = true
        };

        return [rename, limit, rotate, new DropdownMenuSeparator(), revoke];
    }

    private DropdownMenuItem Entry(string text, IconName icon, KeyAction action, ApiKey key) =>
        new(text, icon, OnSelect: EventCallback.Factory.Create(this, () => OpenDialog(action, key.Id)));

    // The page can be clicked behind an open dialog, once the browser closed it by itself or before it shows
    private void OpenDialog(KeyAction action, Guid keyId = default)
    {
        if (_current is { IsOpen: true }) return;

        _hasChanged = false;
        _dialog = new PageDialog(action, keyId, ++_opened, new SecretKeeper(JS));
    }

    // Not for another query of this page, which takes its own out of the address while the dialog stays
    private void LeaveQuestion(string address)
    {
        var target = Navigation.ToAbsoluteUri(address);
        var current = new Uri(Navigation.Uri);

        if (target.AbsolutePath != current.AbsolutePath) _current?.Leave();
    }

    private ApiKeyOverview? TargetOf(PageDialog dialog) =>
        _keys?.FirstOrDefault(overview => overview.Key.Id == dialog.KeyId);

    private async Task CloseDialogAsync()
    {
        var isLost = IsOpenerGone(_dialog);
        _dialog = null;
        _current = null;

        if (isLost && _issueButton is not null) await _issueButton.FocusAsync();
    }

    // A revoked key has no menu to return to, and a new secret's opener is gone, so focus goes to the page's action
    private bool IsOpenerGone(PageDialog? dialog) =>
        dialog?.Action switch
        {
            KeyAction.Issue or KeyAction.Rotate => _hasChanged,
            KeyAction.Rename or KeyAction.Limit or KeyAction.Revoke => TargetOf(dialog)?.Key.RevokedAt is not null,
            _ => false
        };

    public async ValueTask DisposeAsync()
    {
        _live.ForEach(live => live.Dispose());
        await _left.CancelAsync();
        _left.Dispose();
        if (_address is not null) await _address.DisposeAsync();
    }

    // Its number makes a dialog opened again a new one
    private sealed record PageDialog(KeyAction Action, Guid KeyId, int Number, SecretKeeper Keeper);
}
