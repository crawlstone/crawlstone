using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Ui.Primitives;

namespace Crawlstone.Components.ApiKeys;

public partial class KeyDialogBase
{
    /// <summary>What says that the change failed once the dialog is gone; none where nobody can leave it.</summary>
    protected virtual string? FailureTitle => null;

    /// <summary>The name of the key the change is about, for a failure told without the dialog.</summary>
    protected virtual string? FailureSubject => null;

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

    /// <summary>What to do after a refusal, once it shows.</summary>
    protected virtual Task RefusedAsync() => Task.CompletedTask;

    protected void Refuse(string field, string message) =>
        Refuse(new Dictionary<string, string[]>
        {
            [field] = [message]
        });

    private void Refuse(IReadOnlyDictionary<string, string[]> problems)
    {
        _problems = problems;
        _isRefused = true;
    }

    private void Show(CrawlstoneError error)
    {
        if (error.Details is { } details)
            Refuse(details);
        else
            Failure = error.Message;
    }

    private void ClearProblems()
    {
        Failure = null;
        _problems = new Dictionary<string, string[]>();
    }
}
