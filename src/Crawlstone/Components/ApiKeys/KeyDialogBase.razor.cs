using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Ui.Primitives;

namespace Crawlstone.Components.ApiKeys;

public partial class KeyDialogBase
{
    /// <summary>
    /// Runs one change at a time and tells the page about it.
    /// </summary>
    protected Task RunAsync(Func<Task> change)
    {
        if (!CanChange) return Task.CompletedTask;

        Failure = null;
        return Keeper.RunAsync(() => TryAsync(async () =>
        {
            await change();
            await OnChanged.InvokeAsync();
        }));
    }

    /// <summary>
    /// Makes the one key of this dialog and shows it before the page hears of it.
    /// </summary>
    protected async Task MakeKeyAsync(Func<Task<IssuedApiKey>> make)
    {
        if (!CanChange) return;

        Failure = null;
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
            TellWhenGone(refusal.Message);
            await RefusedAsync();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Failure = "Crawlstone couldn't save this. Check the key, then try again.";
            TellWhenGone(Failure);
        }
    }

    // It stays until dismissed: the person is busy with another page
    private void TellWhenGone(string reason)
    {
        if (!_isGone || FailureTitle is not { } title) return;

        Toasts.ShowPersistent(title, $"{FailureSubject}: {reason}", Tone.Danger);
    }

    // Beside the field it names, or below them all
    private void Show(CrawlstoneError error)
    {
        if (error.Details is { } details && Form?.Show(details) is true) return;

        Failure = error.Message;
    }
}
