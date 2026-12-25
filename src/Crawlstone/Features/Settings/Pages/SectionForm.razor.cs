using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Ui.Foundations.Buttons;
using Crawlstone.Ui.Primitives.Focus;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Features.Settings.Pages;

/// <summary>
/// The settings of a section, saved together. What was typed stays while somebody else changes them, and is saved only
/// over the revision it was typed on.
/// </summary>
public sealed partial class SectionForm : IAsyncDisposable
{
    private const string Overtaken = "Someone changed these settings meanwhile. Look at them and try again.";

    private readonly DeferredFocus _focus = new();

    // What was typed and not saved, by setting name
    private readonly Dictionary<string, string> _drafts = [];

    private Dictionary<string, string> _errors = [];

    private ElementReference _root;

    private Button? _save;

    // The revision the drafts belong to
    private int _baseRevision;

    private int _askedRevision;

    private string? _failure;

    private bool _asking;

    private bool _pending;

    private bool _saved;

    [Inject]
    private ISettingsEditor Editor { get; set; } = null!;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [Inject]
    private ILogger<SectionForm> Logger { get; set; } = null!;

    [Parameter, EditorRequired]
    public SectionState State { get; set; } = null!;

    [Parameter, EditorRequired]
    public Caller By { get; set; } = null!;

    /// <summary>Tries what the section names, where its feature has a test.</summary>
    [Parameter]
    public ISettingsTest? Test { get; set; }

    /// <summary>Raised after a change, so the page reads every section again.</summary>
    [Parameter]
    public EventCallback Changed { get; set; }

    private FocusModule FocusOf => field ??= new(JS);

    private bool IsOvertaken => !_pending && _drafts.Count > 0 && State.Revision != _baseRevision;

    protected override void OnAfterRender(bool firstRender) => _focus.RenderShown();

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // The button takes no focus while it loads
        if (!_pending) await _focus.ApplyAsync();
    }

    private string ShownOf(SettingState state) =>
        _drafts.GetValueOrDefault(state.Setting.Name) ?? state.Value ?? "";

    private static string DescriptionOf(SettingState state) =>
        state switch
        {
            { Setting.IsSecret: false } => state.Setting.Help,
            { IsSet: true } => $"{state.Setting.Help} One is set. Leave this empty to keep it.",
            _ => $"{state.Setting.Help} None is set."
        };

    private void Type(SettingState state, string? text)
    {
        if (_drafts.Count == 0) _baseRevision = State.Revision;

        _saved = false;
        _errors.Remove(state.Setting.Name);
        if (text == (state.Value ?? "")) _drafts.Remove(state.Setting.Name);
        else _drafts[state.Setting.Name] = text ?? "";
    }

    private Task SaveAsync()
    {
        if (IsOvertaken) return Task.CompletedTask;

        var revision = _drafts.Count > 0 ? _baseRevision : State.Revision;
        var values = _drafts.ToDictionary(draft => draft.Key, draft => (string?)draft.Value);

        return SaveAsync(values, revision);
    }

    private void AskReset()
    {
        _askedRevision = State.Revision;
        _asking = true;
    }

    // One question, one reset: a second click can arrive after the dialog's answer
    private Task ResetAsync()
    {
        if (!_asking) return Task.CompletedTask;

        _asking = false;
        var values = State.Settings.ToDictionary(setting => setting.Setting.Name, _ => (string?)null);

        return SaveAsync(values, _askedRevision);
    }

    private async Task SaveAsync(Dictionary<string, string?> values, int revision)
    {
        if (_pending) return;

        _pending = true;
        _saved = false;
        _failure = null;
        _errors = [];

        try
        {
            var result = await Editor.SaveAsync(State.Section, values, revision, By, CancellationToken.None);
            Take(result);
            await Changed.InvokeAsync();
        }
        catch (Exception exception)
        {
            // The exception's type alone: a message could quote a value, which may be a secret
            Logger.LogWarning(
                "Saving {Section} failed with {Exception}", State.Section.Name, exception.GetType().Name);
            _failure = "Couldn't save. Try again.";
        }
        finally
        {
            _pending = false;
            _focus.Ask(FocusSaveAsync);
        }
    }

    private void Take(SaveResult result)
    {
        switch (result.Outcome)
        {
            case SettingOutcome.Refused:
                _errors = result.Failures
                    .GroupBy(failure => failure.Name)
                    .ToDictionary(group => group.Key, group => string.Join(' ', group.Select(item => item.Message)));
                break;
            case SettingOutcome.Conflict:
                // With drafts the form says so itself once it has the newer state
                if (_drafts.Count == 0) _failure = Overtaken;
                break;
            default:
                _drafts.Clear();
                _saved = true;
                break;
        }
    }

    private void LoadTheirs()
    {
        _drafts.Clear();
        _errors = [];
        _focus.Ask(FocusSaveAsync);
    }

    // Whoever has left the form keeps the focus
    private ValueTask FocusSaveAsync() => FocusOf.FocusFromAsync(_root, _save?.Element);

    // Safe as an element's id and in a selector
    private string IdOf(string name) => $"setting-{State.Section.Name}-{name}".ToLowerInvariant();

    public ValueTask DisposeAsync() => FocusOf.DisposeAsync();
}
