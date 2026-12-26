using Crawlstone.Common.Secrets;
using Crawlstone.Components.Secrets;
using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Ui.Foundations.Buttons;
using Crawlstone.Ui.Primitives.Focus;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Features.Settings.Pages;

/// <summary>
/// The secret Crawlstone makes itself: shown once, when it is rotated. A rotation goes with the revision the browser is
/// known to have shown, so a click from before somebody else's rotation never ends theirs unseen.
/// </summary>
public sealed partial class SecretSection : IAsyncDisposable
{
    private ElementReference _root;

    private Button? _rotate;

    // The newest revision the browser has shown for certain
    private int _shownRevision;

    // The revision the open question is about
    private int _askedRevision;

    // The one that holds the new secret: a higher one has replaced it
    private int? _rotatedRevision;

    private bool _asking;

    private bool _pending;

    private string? _failure;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [Inject]
    private IServiceProvider Services { get; set; } = null!;

    [Inject]
    private ILogger<SecretSection> Logger { get; set; } = null!;

    [Parameter, EditorRequired]
    public SectionState State { get; set; } = null!;

    [Parameter, EditorRequired]
    public ISecretRotation Rotation { get; set; } = null!;

    [Parameter, EditorRequired]
    public Caller By { get; set; } = null!;

    /// <summary>Raised after a rotation, so the page reads every section again.</summary>
    [Parameter]
    public EventCallback Changed { get; set; }

    private RenderWatch<int> Shown => field ??= new(Services, HasShown, SecretDialog.ReadingTime);

    private SecretKeeper Keeper => field ??= new(JS);

    private FocusModule FocusOf => field ??= new(JS);

    private SettingState Setting => State.Settings.Single();

    private string? ReplacedNote =>
        State.Revision > _rotatedRevision
            ? $"{State.ChangedBy ?? "Someone"} changed the secret again meanwhile. This one no longer works."
            : null;

    private string Effect =>
        State switch
        {
            { Problem: SettingProblem.MustBeEnteredAgain } =>
                "Crawlstone can't read the stored secret. Receivers need the new one to verify deliveries.",
            _ when Setting.IsSet =>
                "The old secret stops at once. Receivers can't verify deliveries until they have the new one.",
            _ => "There is no secret yet. Receivers need the new one to verify deliveries."
        };

    // Nothing can be clicked before the first render
    protected override void OnInitialized() => _shownRevision = State.Revision;

    protected override void OnAfterRender(bool firstRender) => Shown.RenderShown();

    private void HasShown(int revision)
    {
        _shownRevision = Math.Max(_shownRevision, revision);
        StateHasChanged();
    }

    private void Ask()
    {
        _failure = null;
        _askedRevision = _shownRevision;
        _asking = true;
    }

    private void Cancel()
    {
        if (!_pending) _asking = false;
    }

    private async Task RotateAsync()
    {
        // A second rotation would replace the secret on its way, which nobody could read again
        if (!_asking || _pending) return;

        _pending = true;

        try
        {
            var isAnswered = await Keeper.MakeAsync(MakeSecretAsync);
            if (isAnswered) await Changed.InvokeAsync();
            else _failure = "The browser didn't answer, so nothing was rotated. Try again.";
        }
        catch (Exception exception)
        {
            Logger.LogWarning("Rotating {Section} failed with {Exception}", Rotation.Section, exception.GetType().Name);

            // It may be saved all the same, when the connection broke as it was
            _failure = "Crawlstone can't tell whether the secret was rotated. Rotate it again to be sure.";
            await Changed.InvokeAsync();
        }
        finally
        {
            _asking = false;
            _pending = false;
        }
    }

    // Null for a conflict, which made none
    private async Task<string?> MakeSecretAsync()
    {
        var secret = await Rotation.RotateAsync(_askedRevision, By, CancellationToken.None);
        if (secret is null)
        {
            _failure = "Someone changed the secret meanwhile, so nothing was rotated.";
            return null;
        }

        _rotatedRevision = secret.Revision;
        _shownRevision = Math.Max(_shownRevision, secret.Revision);

        return secret.Value;
    }

    // The button in the dialog that made the secret is gone
    private Task FocusRotateAsync() => FocusOf.FocusFromAsync(_root, _rotate?.Element).AsTask();

    public async ValueTask DisposeAsync()
    {
        Shown.Dispose();
        await FocusOf.DisposeAsync();
    }
}
