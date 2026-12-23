using Microsoft.JSInterop;

namespace Crawlstone.Components.Secrets;

/// <summary>
/// Asks the browser for an answer. Both sides keep their order, so once it is here the browser has shown everything
/// rendered before, and every click that was sent without seeing it has arrived.
/// </summary>
internal sealed class BrowserEcho(IJSRuntime js)
{
    // A call sent while the line is broken is never sent again, unlike what a page shows
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>False when no answer came: the browser is gone or its line is broken.</summary>
    public async Task<bool> AnswersAsync()
    {
        try
        {
            await js.InvokeVoidAsync("Date.now", Timeout);
            return true;
        }
        catch (Exception exception) when (exception is JSException or JSDisconnectedException or TaskCanceledException)
        {
            return false;
        }
    }
}
