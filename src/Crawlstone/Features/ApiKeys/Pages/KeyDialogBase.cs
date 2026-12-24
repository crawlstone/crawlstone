using Crawlstone.Components.Secrets;
using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Ui.Forms.TextInputs;
using Crawlstone.Ui.Overlays.Toasts;
using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Features.ApiKeys.Pages;

/// <summary>
/// What the dialogs of the page share: each is made when it opens, closes itself, and tells the page to remove it once
/// the browser has closed it. A refusal shows in the dialog, beside the field it names, and keeps what was typed.
/// Over a slow line clicks arrive that were meant for what the browser showed before, so nothing closes the dialog
/// while its change runs or before its new key was stored, and nothing changes a second time: see
/// <see cref="SecretKeeper"/>.
/// </summary>
public abstract class KeyDialogBase : ComponentBase, IDisposable
{
    protected const string NewKeyTitle = "Copy your new key";

    protected const string NewKeyDescription = "Crawlstone shows this key only once. Store it before you close this.";

    protected const string NewKeyLabel = "The new API key";

    private IReadOnlyDictionary<string, string[]> _problems = new Dictionary<string, string[]>();

    private bool _isRefused;

    // Somebody left the page under a running change, whose failure has no dialog to show in
    private bool _isGone;

    [Inject]
    protected ApiKeyAdministration Keys { get; set; } = null!;

    [Inject]
    protected ToastService Toasts { get; set; } = null!;

    /// <summary>What the page's lock and this dialog know of its change and of the key it makes.</summary>
    [Parameter, EditorRequired]
    public SecretKeeper Keeper { get; set; } = null!;

    /// <summary>Who is signed in, whom the audit log names.</summary>
    [Parameter, EditorRequired]
    public Caller By { get; set; } = null!;

    /// <summary>Raised after a change, so the list shows it.</summary>
    [Parameter]
    public EventCallback OnChanged { get; set; }

    /// <summary>Raised once the dialog is closed.</summary>
    [Parameter]
    public EventCallback OnDone { get; set; }

    /// <summary>False once it was cancelled or is done, before the browser has closed it.</summary>
    public bool IsOpen => IsAsking || Keeper.IsShowing;

    /// <summary>What the dialog asks can still be answered: it made no key yet and was not cancelled.</summary>
    protected bool IsAsking { get; private set; } = true;

    /// <summary>The key this dialog made, which nobody can show again.</summary>
    protected IssuedApiKey? Issued { get; private set; }

    protected bool IsBusy => Keeper.IsUnderWay;

    protected bool CanChange => IsAsking && !IsBusy;

    /// <summary>A refusal that names no field.</summary>
    protected string? Failure { get; private set; }

    /// <summary>The first field the refusal names, to be put right.</summary>
    protected virtual Input? RefusedInput => null;

    /// <summary>What says that the change failed once the dialog is gone; none where nobody can leave it.</summary>
    protected virtual string? FailureTitle => null;

    /// <summary>The name of the key the change is about, for a failure told without the dialog.</summary>
    protected virtual string? FailureSubject => null;

    protected string? ProblemOf(string field) =>
        _problems.TryGetValue(field, out var messages)
            ? messages[0]
            : null;

    protected void Refuse(string field, string message) =>
        Refuse(new Dictionary<string, string[]>
        {
            [field] = [message]
        });

    /// <summary>Closes it once its change is done; one that made a key stays open until that was stored.</summary>
    protected void Close() => IsAsking = false;

    /// <summary>Closes it for somebody who changed their mind, which is too late once the change runs.</summary>
    protected void Cancel()
    {
        if (!IsBusy) Close();
    }

    /// <summary>Takes the question back for somebody who leaves the page.</summary>
    public void Leave()
    {
        Cancel();
        StateHasChanged();
    }

    // A browser may close a dialog the page holds open, as on a second Escape: it opens again and is not done
    protected Task OnDialogClosedAsync() =>
        IsOpen
            ? Task.CompletedTask
            : OnDone.InvokeAsync();

    // After the render that shows the errors, so the field is read with its own
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_isRefused) return;

        _isRefused = false;
        if (RefusedInput is { } input) await input.FocusAsync();
    }

    // Runs one change at a time and tells the page about it
    protected Task RunAsync(Func<Task> change)
    {
        if (!CanChange) return Task.CompletedTask;

        ClearProblems();
        return Keeper.RunAsync(() => TryAsync(async () =>
        {
            await change();
            await OnChanged.InvokeAsync();
        }));
    }

    // Makes the one key of this dialog and shows it before the page hears of it
    protected async Task MakeKeyAsync(Func<Task<IssuedApiKey>> make)
    {
        if (!CanChange) return;

        ClearProblems();
        var isAnswered = await Keeper.MakeAsync(async () =>
        {
            await TryAsync(async () => Issued = await make());
            return Issued?.Secret.Reveal();
        });

        if (!isAnswered) Failure = "The browser didn't answer, so no key was made. Try again.";
        if (Issued is null) return;

        Close();
        await OnChanged.InvokeAsync();
    }

    private async Task TryAsync(Func<Task> change)
    {
        try
        {
            await change();
        }
        catch (CrawlstoneException refusal)
        {
            Show(refusal.Error);
            TellWhenGone();
            await RefusedAsync();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Failure = "Crawlstone couldn't save this. Check the key, then try again.";
            TellWhenGone();
        }
    }

    // It stays until dismissed: the person is busy with another page
    private void TellWhenGone()
    {
        if (!_isGone || FailureTitle is not { } title) return;

        var reason = Failure ?? _problems.Values.First()[0];
        Toasts.ShowPersistent(title, $"{FailureSubject}: {reason}", Tone.Danger);
    }

    private void ClearProblems()
    {
        Failure = null;
        _problems = new Dictionary<string, string[]>();
    }

    /// <summary>What to do after a refusal, once it shows.</summary>
    protected virtual Task RefusedAsync() => Task.CompletedTask;

    private void Show(CrawlstoneError error)
    {
        if (error.Details is { } details)
            Refuse(details);
        else
            Failure = error.Message;
    }

    private void Refuse(IReadOnlyDictionary<string, string[]> problems)
    {
        _problems = problems;
        _isRefused = true;
    }

    public void Dispose() => _isGone = true;
}
