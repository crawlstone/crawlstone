using Microsoft.JSInterop;

namespace Crawlstone.Common.Secrets;

// Asks the browser to answer: by then it has shown all earlier renders, and clicks made before that have arrived
internal sealed class BrowserEcho(IJSRuntime js)
{
    // A call sent while the line is broken is never sent again, unlike what a page shows
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    // False when no answer came: the browser is gone or its line is broken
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
