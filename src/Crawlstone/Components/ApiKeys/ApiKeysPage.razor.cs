using Crawlstone.Common.Secrets;
using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Infrastructure.Live;
using Crawlstone.Ui.Foundations.Icons;
using Crawlstone.Ui.Overlays.Menus;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.ApiKeys;

public partial class ApiKeysPage
{
    private int _loads;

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

    // Taken out of the address once used, so the palette can ask again. Not before: the first render comes earlier
    private async Task DropActionAsync()
    {
        if (!_isAsked) return;

        _isAsked = false;
        await _address.ClearAsync("action");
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

    // A revoked key has no menu to return to, and a new secret's opener is gone, so focus goes to the page's action
    private bool IsOpenerGone(PageDialog? dialog) =>
        dialog?.Action switch
        {
            KeyAction.Issue or KeyAction.Rotate => _hasChanged,
            KeyAction.Rename or KeyAction.Limit or KeyAction.Revoke => TargetOf(dialog)?.Key.RevokedAt is not null,
            _ => false
        };

    // Its number makes a dialog opened again a new one
    private sealed record PageDialog(KeyAction Action, Guid KeyId, int Number, SecretKeeper Keeper);
}

/// <summary>What a dialog of the page does.</summary>
internal enum KeyAction
{
    Issue,
    Rename,
    Limit,
    Rotate,
    Revoke
}
