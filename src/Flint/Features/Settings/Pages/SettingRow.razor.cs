using Flint.Components.Ui.Forms;
using Flint.Components.Ui.Foundations;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Settings;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;

namespace Flint.Features.Settings.Pages;

/// <summary>
/// One setting and its control. A switch or choice saves as it changes; typed values keep a draft, which a change
/// from elsewhere never takes away.
/// </summary>
public sealed partial class SettingRow
{
    private Input? _input;

    private Textarea? _textarea;

    private Select<string>? _select;

    private Button? _replace;

    private Button? _rotate;

    private NewSecret? _secret;

    // Null while nothing is being typed
    private string? _draft;

    private bool _replacing;

    // The version the draft was started on, or the newest one the person was told of
    private int _baseVersion;

    // Null before the first parameters, since a setting never changed has version 0
    private int? _seenVersion;

    private bool _elsewhere;

    private bool _pending;

    private bool _saved;

    private bool _confirmingReset;

    private bool _confirmingRotate;

    private string? _newSecret;

    // The new secret can't be put away before a copy of it was tried
    private bool _copyTried;

    // Set once somebody tried to leave the new secret
    private bool _heldBack;

    // The Save button's click was the second or later of a double click
    private bool _repeatedSave;

    private string? _error;

    // Where the keyboard goes once the next render shows it
    private Func<ValueTask>? _focus;

    [Inject]
    private ISettingsEditor Editor { get; set; } = null!;

    [Inject]
    private ILogger<SettingRow> Logger { get; set; } = null!;

    [Parameter, EditorRequired]
    public SettingState State { get; set; } = null!;

    [Parameter, EditorRequired]
    public Caller By { get; set; } = null!;

    /// <summary>Raised after a change, so the page reads every setting again.</summary>
    [Parameter]
    public EventCallback Changed { get; set; }

    private SettingDefinition Definition => State.Definition;

    private string Path => Definition.Path;

    private string Shown => _draft ?? State.Value ?? "";

    protected override void OnParametersSet()
    {
        var isNews = State.Version > _seenVersion;
        _seenVersion = State.Version;

        // While this row saves, the news is its own
        if (!isNews || _pending || (_draft is null && !_replacing) || State.Version <= _baseVersion) return;

        _elsewhere = true;
        _baseVersion = State.Version;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focus is not { } focus) return;

        _focus = null;
        await focus();
    }

    private void Type(string? text)
    {
        if (_draft is null && !_replacing) _baseVersion = State.Version;

        _draft = text ?? "";
        _saved = false;
        _error = null;
        if (!Definition.IsSecret && _draft == State.Value && !_elsewhere) _draft = null;
    }

    private void Replace()
    {
        _replacing = true;
        _draft = "";
        _baseVersion = State.Version;
        _saved = false;
        _focus = () => _input?.FocusAsync() ?? ValueTask.CompletedTask;
    }

    private Task CancelAsync()
    {
        Discard();
        _focus = FocusControl;

        return Task.CompletedTask;
    }

    private Task OnKeyDownAsync(KeyboardEventArgs args) =>
        args.Key == "Escape" && !_pending && (_draft is not null || _replacing)
            ? CancelAsync()
            : Task.CompletedTask;

    private Task ToggleAsync(bool on) => SaveAsync(on ? "true" : "false", State.Version);

    private Task ChooseAsync(string? choice) => SaveAsync(choice ?? "", State.Version);

    private async Task SaveAsync()
    {
        // A second click would save over a conflict nobody has seen
        if (_draft is not { } draft || _pending || _repeatedSave) return;

        await SaveAsync(draft, _baseVersion);
    }

    private Task SaveAsync(string value, int version) =>
        ApplyAsync(() => Editor.ChangeAsync(Path, value, version, By, CancellationToken.None));

    private async Task AskResetAsync()
    {
        if (Definition.IsSecret)
        {
            _confirmingReset = true;
            return;
        }

        await ResetAsync();
    }

    // One question, one reset: a second click can arrive after the dialog's answer
    private Task ConfirmResetAsync() =>
        _confirmingReset
            ? ResetAsync()
            : Task.CompletedTask;

    private Task ResetAsync()
    {
        _confirmingReset = false;
        Discard();

        return ApplyAsync(() => Editor.ResetAsync(Path, State.Version, By, CancellationToken.None));
    }

    private async Task ApplyAsync(Func<Task<SettingResult>> change)
    {
        if (_pending) return;

        _pending = true;
        _saved = false;
        _elsewhere = false;
        _error = null;

        try
        {
            var result = await change();
            Took(result);
            _focus = FocusControl;
            await Changed.InvokeAsync();
        }
        catch (Exception exception)
        {
            // The exception's type alone: a message could quote the value, which may be a secret
            Logger.LogWarning("Saving {Setting} failed with {Exception}", Path, exception.GetType().Name);
            _error = "Couldn't save. Try again.";
        }
        finally
        {
            _pending = false;
        }
    }

    private void Took(SettingResult result)
    {
        switch (result.Outcome)
        {
            case SettingOutcome.Conflict:
                _elsewhere = true;
                _baseVersion = result.State.Version;
                break;
            case SettingOutcome.Refused:
                _error = string.Join(' ', result.Problems);
                break;
            default:
                Discard();
                _saved = true;
                break;
        }
    }

    private async Task RotateAsync()
    {
        // A second rotation would replace the secret on its way, which nobody could read again
        if (!_confirmingRotate || _pending) return;

        _pending = true;
        _error = null;
        _elsewhere = false;

        try
        {
            var secret = await Editor.RotateAsync(Path, State.Version, By, CancellationToken.None);
            _confirmingRotate = false;
            _copyTried = false;
            _heldBack = false;
            _newSecret = secret;
            _elsewhere = secret is null;
            await Changed.InvokeAsync();
        }
        catch (Exception exception)
        {
            Logger.LogWarning("Rotating {Setting} failed with {Exception}", Path, exception.GetType().Name);
            _error = "Couldn't rotate the secret. Try again.";
        }
        finally
        {
            _confirmingRotate = false;
            _pending = false;
        }
    }

    private void CancelRotate()
    {
        if (!_pending) _confirmingRotate = false;
    }

    // A secret on its way or on screen: nobody can show it again once the page is gone
    private bool MustStay => (_confirmingRotate && _pending) || _newSecret is not null;

    private void HoldNavigation(LocationChangingContext navigation)
    {
        if (!MustStay) return;

        navigation.PreventNavigation();
        _heldBack = _newSecret is not null;
    }

    private void CopyTried()
    {
        _copyTried = true;
        _heldBack = false;
    }

    // The button that rotated is gone, so focus goes to what has to happen next
    private Task FocusCopyAsync() => _secret?.FocusAsync().AsTask() ?? Task.CompletedTask;

    // A second Escape closes a dialog the page holds open: a secret still to be stored opens it again
    private Task OnSecretClosedAsync() =>
        _newSecret is null
            ? _rotate?.FocusAsync().AsTask() ?? Task.CompletedTask
            : Task.CompletedTask;

    private void Discard()
    {
        _draft = null;
        _replacing = false;
        _elsewhere = false;
        _error = null;
    }

    // Saving removes the focused button; a removed control keeps its reference, so the kind says what is shown
    private ValueTask FocusControl() =>
        Definition switch
        {
            { IsSecret: true } when !_replacing => _replace?.FocusAsync() ?? ValueTask.CompletedTask,
            { Kind: SettingKind.List } => _textarea?.FocusAsync() ?? ValueTask.CompletedTask,
            { Kind: SettingKind.Choice } => _select?.FocusAsync() ?? ValueTask.CompletedTask,
            { Kind: SettingKind.Switch } => ValueTask.CompletedTask,
            _ => _input?.FocusAsync() ?? ValueTask.CompletedTask
        };

    private static string? InputModeOf(SettingKind kind) =>
        kind switch
        {
            SettingKind.WholeNumber => "numeric",
            SettingKind.Number => "decimal",
            _ => null
        };
}
