using Crawlstone.Components.Secrets;
using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Ui.Forms.Selects;
using Crawlstone.Ui.Forms.TextInputs;
using Crawlstone.Ui.Forms.Toggles;
using Crawlstone.Ui.Foundations.Buttons;
using Crawlstone.Ui.Primitives.Focus;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Crawlstone.Features.Settings.Pages;

/// <summary>
/// One setting and its control. A switch or choice saves as it changes; typed values keep a draft, which a change
/// from elsewhere never takes away. Whatever is sent goes with the version the browser is known to have shown, so
/// a click that was on its way as somebody else's change came is a conflict, and never undoes it unseen.
/// </summary>
public sealed partial class SettingRow : IAsyncDisposable
{
    /// <summary>How long news stands on screen before a click counts as given on it.</summary>
    public static readonly TimeSpan ReadingTime = SecretDialog.ReadingTime;

    private Input? _input;

    private Textarea? _textarea;

    private Select<string>? _select;

    private Button? _replace;

    private Button? _rotate;

    // Null while nothing is being typed
    private string? _draft;

    private bool _replacing;

    // The version the draft was started on, or the newest one the person saw a warning of
    private int _baseVersion;

    // The newest version the browser has shown for certain
    private int _shownVersion;

    private bool _toldUnsaved;

    // Null before the first parameters, since a setting never changed has version 0
    private int? _seenVersion;

    private bool _elsewhere;

    private bool _pending;

    // The version the last change left behind, until the next one begins
    private int? _savedVersion;

    private bool _confirmingReset;

    private bool _confirmingRotate;

    // Where the page goes under the open question, by a search for example
    private string? _nextAddress;

    // The version an open question is about: the answer to it holds for no other
    private int _askedVersion;

    // The version that holds the new secret: a higher one has replaced it
    private int? _rotatedVersion;

    // Whether that change was a rotation, which its dialog told of, so the row says nothing
    private bool _rotated;

    // The Save button's click was the second or later of a double click
    private bool _repeatedSave;

    private string? _error;

    // Where the keyboard goes once the browser shows it
    private readonly DeferredFocus _focus = new();

    // The row, which the focus moves within: somebody who has left it keeps the focus
    private ElementReference _row;

    [Inject]
    private ISettingsEditor Editor { get; set; } = null!;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [Inject]
    private IServiceProvider Services { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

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

    // The page's address is about to change, and this row may be gone with it
    private bool IsAddressChanging =>
        _nextAddress is { } next && next != new Uri(Navigation.Uri).AbsoluteUri;

    private RenderWatch<ShownRow> Shown => field ??= new(Services, HasShown, ReadingTime);

    private SecretKeeper Keeper => field ??= new(JS);

    private FocusModule FocusOf => field ??= new(JS);

    // Something newer is on its way to the browser: the state itself, or the warning beside a draft
    private bool IsAhead => State.Version > (_elsewhere ? Math.Min(_shownVersion, _baseVersion) : _shownVersion);

    private bool IsUnsaved => _draft is not null || _replacing;

    // Somebody replaced the new secret while it was still on screen
    private string? ReplacedNote =>
        State.Version > _rotatedVersion
            ? $"{State.ChangedBy ?? "Someone"} changed the secret again meanwhile. This one no longer works."
            : null;

    // A secret Crawlstone makes itself has nothing to go back to but none, and then nothing it signs can leave
    private bool CanReset => !IsRemoval || !Editor.CanRotate(Path);

    private bool IsRemoval => Definition.IsSecret && !State.HasDefault;

    private string ResetVerb => IsRemoval ? "Remove" : "Reset to default";

    private string ResetEffect =>
        IsRemoval ? "Nothing takes its place." : "The one Crawlstone was started with applies.";

    private string RotateEffect =>
        State switch
        {
            { IsSet: true } =>
                "The old secret stops at once. Receivers can't verify deliveries until they have the new one.",
            { Problem: SettingProblem.MustBeEnteredAgain } =>
                "Crawlstone can't read the stored secret. Receivers need the new one to verify deliveries.",
            _ => "There is no secret yet. Receivers need the new one to verify deliveries."
        };

    // Somebody changed it after this row's own change, which the outcome says, with who it was
    private bool IsOvertaken => State.Version > _savedVersion;

    private string Outcome =>
        IsOvertaken
            ? $"{State.ChangedBy ?? "Someone"} changed it after you"
            : _savedVersion is null || _rotated
                ? ""
                : "Saved";

    private string ShownValue => _draft ?? State.Value ?? "";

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

    protected override void OnAfterRender(bool firstRender)
    {
        Shown.RenderShown();
        _focus.RenderShown();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_toldUnsaved != IsUnsaved)
        {
            _toldUnsaved = IsUnsaved;
            await UnsavedChanged.InvokeAsync(_toldUnsaved);
        }

        // A field takes no focus while it saves and is disabled
        if (!_pending) await _focus.ApplyAsync();
    }

    private void HasShown(ShownRow row)
    {
        _shownVersion = Math.Max(_shownVersion, row.Version);
        if (row.IsWarned) _baseVersion = Math.Max(_baseVersion, row.Version);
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
        _focus.Ask(() => MoveFocusAsync(_input?.Element));
    }

    private Task CancelAsync()
    {
        Discard();
        _focus.Ask(FocusControl);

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
        _nextAddress = null;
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
            var isConflict = result.Outcome is SettingOutcome.Conflict;
            if (!isConflict) Took(result);

            await Changed.InvokeAsync();

            // Told together with what it is now, and only once it can be saved over
            if (isConflict) Took(result);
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
            // Only a render from here on shows the control enabled
            _focus.Ask(FocusControl);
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
                _rotated = false;
                break;
        }
    }

    // Whoever made a version needs no browser to have seen it
    private void KnowOwn(int version) => _shownVersion = Math.Max(_shownVersion, version);

    private async Task RotateAsync()
    {
        // A second rotation would replace the secret on its way, which nobody could read again
        if (!_confirmingRotate || _pending) return;

        // Nor would anybody see it when the search takes the row away
        if (IsAddressChanging)
        {
            CancelRotate();
            return;
        }

        _pending = true;
        _savedVersion = null;
        _error = null;
        var version = _askedVersion;

        try
        {
            var isAnswered = await Keeper.MakeAsync(() => MakeSecretAsync(version));
            if (isAnswered) await Changed.InvokeAsync();
            else _error = "The browser didn't answer, so nothing was rotated. Try again.";
        }
        catch (Exception exception)
        {
            Logger.LogWarning("Rotating {Setting} failed with {Exception}", Path, exception.GetType().Name);
            // It may be saved all the same, when the connection broke as it was
            _error = "Crawlstone can't tell whether the secret was rotated. Rotate it again to be sure.";
            await Changed.InvokeAsync();
        }
        finally
        {
            _confirmingRotate = false;
            _pending = false;
        }
    }

    // Null for a conflict, which made none
    private async Task<string?> MakeSecretAsync(int version)
    {
        var secret = await Editor.RotateAsync(Path, version, By, CancellationToken.None);
        _rotatedVersion = secret?.Version;
        _elsewhere = secret is null;
        if (secret is not null)
        {
            KnowOwn(secret.Version);
            _savedVersion = secret.Version;
            _rotated = true;
        }

        return secret?.Value;
    }

    // A search of the page keeps its path, and the question
    private void LeaveQuestion(string address)
    {
        var target = Navigation.ToAbsoluteUri(address);
        _nextAddress = target.AbsoluteUri;

        if (target.AbsolutePath != new Uri(Navigation.Uri).AbsolutePath) CancelRotate();
    }

    private void CancelRotate()
    {
        if (!_pending) _confirmingRotate = false;
    }

    // The button in the dialog that made the secret is gone
    private Task FocusRotateAsync() => MoveFocusAsync(_rotate?.Element).AsTask();

    private void Discard()
    {
        _draft = null;
        _replacing = false;
        _elsewhere = false;
        _error = null;
    }

    // Saving removes the focused button; a removed control keeps its reference, so the kind says what is shown
    private ValueTask FocusControl() =>
        MoveFocusAsync(Definition switch
        {
            { IsSecret: true } when !_replacing => _replace?.Element,
            { Kind: SettingKind.List } => _textarea?.Element,
            { Kind: SettingKind.Choice } => _select?.Element,
            { Kind: SettingKind.Switch } => null,
            _ => _input?.Element
        });

    private ValueTask MoveFocusAsync(ElementReference? target) => FocusOf.FocusFromAsync(_row, target);

    public async ValueTask DisposeAsync()
    {
        Shown.Dispose();
        await FocusOf.DisposeAsync();
    }

    private static string? InputModeOf(SettingKind kind) =>
        kind switch
        {
            SettingKind.WholeNumber => "numeric",
            SettingKind.Number => "decimal",
            _ => null
        };

    // What one render of the row holds: a warning that comes later is not part of it
    private sealed record ShownRow(int Version, bool IsWarned);
}
