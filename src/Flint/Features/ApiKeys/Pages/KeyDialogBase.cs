using Flint.Components.Ui.Forms;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Errors;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Flint.Features.ApiKeys.Pages;

/// <summary>
/// What the dialogs of the page share: each is made when it opens, closes itself, and tells the page to remove it once
/// the browser has closed it. A refusal shows in the dialog, beside the field it names, and keeps what was typed.
/// Over a slow line clicks arrive that were meant for what the browser showed before, so nothing closes the dialog
/// while its change runs or before its new key was stored, and nothing changes a second time.
/// </summary>
public abstract class KeyDialogBase : ComponentBase
{
    // A call sent while the line is broken is never sent again, unlike what a page shows
    private static readonly TimeSpan AnswerTimeout = TimeSpan.FromSeconds(10);

    private IReadOnlyDictionary<string, string[]> _problems = new Dictionary<string, string[]>();

    private bool _isRefused;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [Inject]
    protected ApiKeyAdministration Keys { get; set; } = null!;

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
    public bool IsOpen { get; private set; } = true;

    /// <summary>While its change runs, whose outcome is to be told, and until the key it made was stored.</summary>
    public bool MustStay => IsBusy || IsKeyShowing;

    protected bool IsBusy { get; private set; }

    /// <summary>The key this dialog made, which nobody can show again.</summary>
    protected IssuedApiKey? Issued { get; private set; }

    /// <summary>Set once somebody tried to leave the new key.</summary>
    protected bool IsHeldBack { get; private set; }

    /// <summary>Set once a copy of the new key was tried, whether it worked or not.</summary>
    protected bool IsCopyTried { get; private set; }

    private bool IsKeyShowing => IsOpen && Issued is not null;

    protected bool CanChange => IsOpen && !IsBusy && Issued is null;

    /// <summary>A refusal that names no field.</summary>
    protected string? Failure { get; private set; }

    /// <summary>The first field the refusal names, to be put right.</summary>
    protected virtual Input? RefusedInput => null;

    protected string? ProblemOf(string field) =>
        _problems.TryGetValue(field, out var messages)
            ? messages[0]
            : null;

    /// <summary>Tells whoever tries to leave what to do with the new key first.</summary>
    public void HoldBack()
    {
        IsHeldBack = IsKeyShowing;
        StateHasChanged();
    }

    protected void Refuse(string field, string message) =>
        Refuse(new Dictionary<string, string[]>
        {
            [field] = [message]
        });

    /// <summary>Closes it once its change is done.</summary>
    protected void Close() => IsOpen = false;

    /// <summary>Closes it for somebody who changed their mind, which is too late once the change runs.</summary>
    protected void Cancel()
    {
        if (!MustStay) Close();
    }

    protected void CopyTried()
    {
        IsCopyTried = true;
        IsHeldBack = false;
    }

    /// <summary>Closes it with the new key stored, which it can't be before a copy.</summary>
    protected void Store()
    {
        if (IsCopyTried) Close();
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
    protected async Task RunAsync(Func<Task> change)
    {
        if (!CanChange) return;

        IsBusy = true;
        Failure = null;
        _problems = new Dictionary<string, string[]>();

        try
        {
            await change();
            await OnChanged.InvokeAsync();
        }
        catch (FlintException refusal)
        {
            Show(refusal.Error);
            await RefusedAsync();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Failure = "Flint couldn't save this. Check the list, then try again.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Makes the one key of this dialog and shows it before anything else
    protected Task MakeKeyAsync(Func<Task<IssuedApiKey>> make) =>
        RunAsync(async () =>
        {
            await BeSeenAsync();
            Issued = await make();
            StateHasChanged();
        });

    /// <summary>What to do after a refusal, once it shows.</summary>
    protected virtual Task RefusedAsync() => Task.CompletedTask;

    // Asks the browser for an answer after the submit, so no key is made for a page that is gone
    private async Task BeSeenAsync()
    {
        StateHasChanged();
        if (await AnswersAsync()) return;

        const string message = "The browser didn't answer, so no key was made. Try again.";
        throw new FlintException(new FlintError(ErrorCode.InvalidRequest, message));
    }

    /// <summary>
    /// Asks the browser, which answers once it has shown everything rendered before. False when it is gone or its line
    /// is broken.
    /// </summary>
    protected async Task<bool> AnswersAsync()
    {
        try
        {
            await JS.InvokeVoidAsync("Date.now", AnswerTimeout);
            return true;
        }
        catch (Exception exception) when (exception is JSException or JSDisconnectedException or TaskCanceledException)
        {
            return false;
        }
    }

    private void Show(FlintError error)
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
}
