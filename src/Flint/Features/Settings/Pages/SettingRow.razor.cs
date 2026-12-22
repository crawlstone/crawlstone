using Flint.Components.Ui.Forms;
using Flint.Components.Ui.Foundations;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Settings;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Flint.Features.Settings.Pages;

/// <summary>
/// One setting and its control. A switch or choice saves as it changes; typed values keep a draft, which a change
/// from elsewhere never takes away. Whatever is sent goes with the version the browser is known to have shown, so
/// a click that was on its way as somebody else's change came is a conflict, and never undoes it unseen.
/// </summary>
public sealed partial class SettingRow : IDisposable
{
    /// <summary>How long news stands on screen before a click counts as given on it.</summary>
    public static readonly TimeSpan ReadingTime = TimeSpan.FromSeconds(1);

    private Input? _input;

    private Textarea? _textarea;

    private Select<string>? _select;

    private Button? _replace;

    private Button? _rotate;

    private NewSecret? _secret;

    // Null while nothing is being typed
    private string? _draft;

    private bool _replacing;

    // The version the draft was started on, or the newest one the person saw a warning of
    private int _baseVersion;

    // The newest version the browser has shown for certain
    private int _shownVersion;

    private bool _asksBrowser;

    // Something was rendered while the browser was asked, which a lost answer says nothing about
    private bool _mustAskAgain;

    // News is on its way to the screen, or too fresh there to have been read
    private bool _isReading;

    private bool _isGone;

    private bool _toldUnsaved;

    // Null before the first parameters, since a setting never changed has version 0
    private int? _seenVersion;

    private bool _elsewhere;

    private bool _pending;

    // The version the last change left behind, until the next one begins
    private int? _savedVersion;

    private bool _confirmingReset;

    private bool _confirmingRotate;

    // The version an open question is about: the answer to it holds for no other
    private int _askedVersion;

    private RotatedSecret? _newSecret;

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
    private IJSRuntime JS { get; set; } = null!;

    [Inject]
    private TimeProvider Time { get; set; } = null!;

    [Inject]
    private ILogger<SettingRow> Logger { get; set; } = null!;

    [Parameter, EditorRequired]
    public SettingState State { get; set; } = null!;

    [Parameter, EditorRequired]
    public Caller By { get; set; } = null!;

    /// <summary>The newest version in the section, whose settings a test takes together.</summary>
    [Parameter]
    public int SectionVersion { get; set; }

    /// <summary>Whether any row of the section holds something typed and not saved.</summary>
    [Parameter]
    public bool SectionHasUnsaved { get; set; }

    /// <summary>Raised with whether this row holds something unsaved, each time that changes.</summary>
    [Parameter]
    public EventCallback<bool> UnsavedChanged { get; set; }

    /// <summary>Raised after a change, so the page reads every setting again.</summary>
    [Parameter]
    public EventCallback Changed { get; set; }

    private SettingDefinition Definition => State.Definition;

    private string Path => Definition.Path;

    private BrowserEcho Browser => field ??= new(JS);

    // Something newer is on its way to the browser: the state itself, or the warning beside a draft
    private bool IsAhead => State.Version > (_elsewhere ? Math.Min(_shownVersion, _baseVersion) : _shownVersion);

    private bool IsUnsaved => _draft is not null || _replacing;

    // Somebody replaced the new secret while it was still on screen
    private bool IsReplaced => State.Version > _newSecret?.Version;

    // A secret Flint makes itself has nothing to go back to but none, and then nothing it signs can leave
    private bool CanReset => !IsRemoval || !Editor.CanRotate(Path);

    private bool IsRemoval => Definition.IsSecret && !State.HasDefault;

    private string ResetVerb => IsRemoval ? "Remove" : "Reset to default";

    private string ResetEffect =>
        IsRemoval ? "Nothing takes its place." : "The one Flint was started with applies.";

    private string Outcome =>
        State.Version > _savedVersion
            ? $"{State.ChangedBy ?? "Someone"} changed it after you"
            : _savedVersion is null
                ? ""
                : "Saved";

    private string Shown => _draft ?? State.Value ?? "";

    // Nothing can be clicked before the first render
    protected override void OnInitialized() => _shownVersion = State.Version;

    protected override void OnParametersSet()
    {
        var isNews = State.Version > _seenVersion;
        _seenVersion = State.Version;

        // While this row saves, the news is its own
        if (!isNews || _pending || (_draft is null && !_replacing) || State.Version <= _baseVersion) return;

        _elsewhere = true;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_toldUnsaved != IsUnsaved)
        {
            _toldUnsaved = IsUnsaved;
            await UnsavedChanged.InvokeAsync(_toldUnsaved);
        }

        if (_focus is { } focus)
        {
            _focus = null;
            await focus();
        }

        await CatchUpAsync();
    }

    // Moves the versions on to what the browser shows, as soon as it is certain that it does
    private async Task CatchUpAsync()
    {
        _mustAskAgain = _asksBrowser;
        if (_asksBrowser) return;

        _asksBrowser = true;
        if (IsAhead && !_pending) ShowReading(true);

        try
        {
            while (IsAhead && !_pending && !_isGone)
            {
                // What was on its way when it was asked: a warning that came later has not been seen by the answer
                var version = State.Version;
                var isWarned = _elsewhere;
                var isAnswered = await Browser.AnswersAsync();
                if (!isAnswered && !_mustAskAgain) return;

                _mustAskAgain = false;
                if (!isAnswered) continue;

                // Shown is not seen: a finger on its way to "Save" would meet "Save over it"
                await Task.Delay(ReadingTime, Time);

                _shownVersion = Math.Max(_shownVersion, version);
                if (isWarned) _baseVersion = Math.Max(_baseVersion, version);
            }
        }
        finally
        {
            _asksBrowser = false;
            ShowReading(false);
        }
    }

    private void ShowReading(bool isReading)
    {
        if (_isReading == isReading || _isGone) return;

        _isReading = isReading;
        StateHasChanged();
    }

    // Beside news too fresh to have been read it starts with a warning
    private void Begin()
    {
        _baseVersion = _shownVersion;
        _elsewhere = IsAhead;
    }

    private void Type(string? text)
    {
        if (_draft is null && !_replacing) Begin();

        _draft = text ?? "";
        _savedVersion = null;
        _error = null;
        if (!Definition.IsSecret && _draft == State.Value && !_elsewhere) _draft = null;
    }

    private void Replace()
    {
        _replacing = true;
        _draft = "";
        Begin();
        _savedVersion = null;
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

    private Task ToggleAsync(bool on) => SaveAsync(on ? "true" : "false", _shownVersion);

    private Task ChooseAsync(string? choice) => SaveAsync(choice ?? "", _shownVersion);

    private async Task SaveAsync()
    {
        // A second click would save over a conflict nobody has seen
        if (_draft is not { } draft || _pending || _repeatedSave) return;

        await SaveAsync(draft, _baseVersion);
    }

    private Task SaveAsync(string value, int version) =>
        ApplyAsync(() => Editor.ChangeAsync(Path, value, version, By, CancellationToken.None));

    private void AskRotate()
    {
        _askedVersion = _shownVersion;
        _confirmingRotate = true;
    }

    private async Task AskResetAsync()
    {
        _askedVersion = _shownVersion;
        if (Definition.IsSecret) _confirmingReset = true;
        else await ResetAsync();
    }

    // One question, one reset: a second click can arrive after the dialog's answer
    private Task ConfirmResetAsync() =>
        _confirmingReset
            ? ResetAsync()
            : Task.CompletedTask;

    private Task ResetAsync()
    {
        _confirmingReset = false;
        var version = _askedVersion;

        return ApplyAsync(() => Editor.ResetAsync(Path, version, By, CancellationToken.None));
    }

    private async Task ApplyAsync(Func<Task<SettingResult>> change)
    {
        if (_pending) return;

        _pending = true;
        _savedVersion = null;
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
                break;
            case SettingOutcome.Refused:
                _error = string.Join(' ', result.Problems);
                break;
            default:
                Discard();
                if (result.SavedVersion is { } version) KnowOwn(version);
                _savedVersion = result.SavedVersion ?? result.State.Version;
                break;
        }
    }

    // Whoever made a version needs no browser to have seen it
    private void KnowOwn(int version) => _shownVersion = Math.Max(_shownVersion, version);

    private async Task RotateAsync()
    {
        // A second rotation would replace the secret on its way, which nobody could read again
        if (!_confirmingRotate || _pending) return;

        _pending = true;
        _error = null;
        var version = _askedVersion;

        try
        {
            // The old secret would stop for a new one nobody sees
            if (!await Browser.AnswersAsync())
            {
                _error = "The browser didn't answer, so nothing was rotated. Try again.";
                return;
            }

            var secret = await Editor.RotateAsync(Path, version, By, CancellationToken.None);
            _confirmingRotate = false;
            _copyTried = false;
            _heldBack = false;
            _newSecret = secret;
            _elsewhere = secret is null;
            if (secret is not null) KnowOwn(secret.Version);
            await Changed.InvokeAsync();
        }
        catch (Exception exception)
        {
            Logger.LogWarning("Rotating {Setting} failed with {Exception}", Path, exception.GetType().Name);
            // It may be saved all the same, when the connection broke as it was
            _error = "Flint can't tell whether the secret was rotated. Rotate it again to be sure.";
            await Changed.InvokeAsync();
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
    private bool MustStay => (_confirmingRotate && _pending) || (_newSecret is not null && !IsReplaced);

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

    // One that somebody replaced is worth nothing, and may be put away in any way
    private void OnSecretOpenChanged(bool open)
    {
        if (!open && IsReplaced) PutAway();
    }

    // Not by a click from before the browser told that the secret is dead: nobody would know
    private void PutAway()
    {
        if (!IsReplaced || _shownVersion >= State.Version) _newSecret = null;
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

    public void Dispose() => _isGone = true;

    private static string? InputModeOf(SettingKind kind) =>
        kind switch
        {
            SettingKind.WholeNumber => "numeric",
            SettingKind.Number => "decimal",
            _ => null
        };
}
