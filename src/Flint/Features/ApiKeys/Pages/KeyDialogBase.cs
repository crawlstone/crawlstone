using Flint.Components.Ui.Forms;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Errors;
using Microsoft.AspNetCore.Components;

namespace Flint.Features.ApiKeys.Pages;

/// <summary>
/// What the dialogs of the page share: each is made when it opens, closes itself, and tells the page to remove it once
/// the browser has closed it. A refusal shows in the dialog, beside the field it names, and keeps what was typed.
/// </summary>
public abstract class KeyDialogBase : ComponentBase
{
    private IReadOnlyDictionary<string, string[]> _problems = new Dictionary<string, string[]>();

    private bool _isRefused;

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

    protected bool IsOpen { get; private set; } = true;

    protected bool IsBusy { get; private set; }

    /// <summary>A refusal that names no field.</summary>
    protected string? Failure { get; private set; }

    /// <summary>The first field the refusal names, to be put right.</summary>
    protected virtual Input? RefusedInput => null;

    protected string? ProblemOf(string field) =>
        _problems.TryGetValue(field, out var messages)
            ? messages[0]
            : null;

    protected void Refuse(string field, string message) =>
        Refuse(new Dictionary<string, string[]>
        {
            [field] = [message]
        });

    protected void Close() => IsOpen = false;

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
        if (IsBusy) return;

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
