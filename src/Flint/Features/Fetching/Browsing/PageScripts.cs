using System.Text.Json;
using Microsoft.Playwright;

namespace Flint.Features.Fetching.Browsing;

/// <summary>
/// Runs Flint's own scripts beside those of the page: they see its elements, but nothing of what its scripts
/// changed in the language, which old libraries and hostile pages do.
/// </summary>
internal sealed class PageScripts(ICDPSession session, PagePatience patience)
{
    private const string World = "flint";

    // A page that keeps on navigating is taken where it is, or not at all
    private const int Attempts = 5;

    // No event tells of a page that stops itself or is written anew, and the latter may stay open for good. What the
    // actions took as it was, for want of their own time, is waited for again behind them
    private const string Elements =
        """
        async (longest, isWithinAction, isForGood) => {
          const isOld = () => performance.getEntriesByType('navigation')[0]?.domContentLoadedEventStart > 0;
          const areThere = () => document.readyState !== 'loading' || isOld();
          const isTaken = globalThis.taken === 'for good' || (globalThis.taken && isWithinAction);
          if (areThere() || isTaken) return areThere();
          await new Promise(resolve => {
            const end = () => { clearInterval(look); clearTimeout(late); resolve(); };
            const look = setInterval(() => { if (document.readyState === 'complete' || isOld()) end(); }, 100);
            const late = setTimeout(end, longest);
            document.addEventListener('DOMContentLoaded', end);
          });
          globalThis.taken = isForGood ? 'for good' : 'by the actions';
          return areThere();
        }
        """;

    /// <summary>Whether the page a script ran on last had all its elements and was not taken as it was.</summary>
    public bool HadElements { get; private set; } = true;

    /// <summary>Waits until the elements of the page are there, or have taken too long.</summary>
    public Task WaitForElementsAsync() =>
        OnPageAsync(async () =>
        {
            await TryWaitAsync();
            return true;
        });

    /// <summary>Gives these scripts a function that tells Flint a text.</summary>
    public Task BindAsync(string function) => IsolatedWorld.BindAsync(session, World, function);

    /// <summary>Runs the function in every document to come, before the document's own scripts.</summary>
    public Task AddAsync(string function) =>
        session.SendAsync("Page.addScriptToEvaluateOnNewDocument", new Dictionary<string, object>
        {
            ["source"] = $"({function})()",
            ["worldName"] = World
        });

    /// <summary>
    /// The function's result once the elements are there; one that a navigation interrupts runs again on the next
    /// page.
    /// </summary>
    public Task<T?> RunAsync<T>(string function, params object[] arguments) =>
        OnPageAsync(async () =>
        {
            await TryWaitAsync();
            return await TryRunAsync<T>(function, arguments);
        });

    /// <summary>The same on a page whose elements may still be on their way.</summary>
    public Task<T?> RunNowAsync<T>(string function) => OnPageAsync(() => TryRunAsync<T>(function, []));

    private static async Task<T> OnPageAsync<T>(Func<Task<T>> work)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await work();
            }
            catch (PlaywrightException exception) when (attempt < Attempts && IsInterruption(exception))
            {
                // The next page has its own elements to wait for
            }
        }
    }

    private async Task TryWaitAsync()
    {
        var isForGood = !patience.IsShortOfAction;
        var longest = (long)patience.LongestForElements.TotalMilliseconds;
        HadElements = await TryRunAsync<bool>(Elements, [longest, patience.IsWithinAction, isForGood]);
    }

    private async Task<T?> TryRunAsync<T>(string function, object[] arguments)
    {
        var world = await IsolatedWorld.CreateAsync(session, World);
        var answer = await session.SendAsync("Runtime.callFunctionOn", new Dictionary<string, object>
        {
            ["functionDeclaration"] = function,
            ["executionContextId"] = world,
            ["arguments"] = arguments.Select(argument => new { value = argument }).ToArray(),
            ["returnByValue"] = true,
            ["awaitPromise"] = true
        });

        if (answer!.Value.TryGetProperty("exceptionDetails", out _))
            throw new PlaywrightException("A script of Flint failed on the page");

        return answer.Value.GetProperty("result").TryGetProperty("value", out var value)
            ? value.Deserialize<T>(JsonSerializerOptions.Web)
            : default;
    }

    // Chrome says "navigated or closed" of a page that left; of one that is closed, the next attempt tells
    private static bool IsInterruption(PlaywrightException exception) =>
        exception.Message.Contains("navigated", StringComparison.OrdinalIgnoreCase)
        || (!exception.Message.Contains("closed", StringComparison.OrdinalIgnoreCase)
            && (exception.Message.Contains("context", StringComparison.OrdinalIgnoreCase)
                || exception.Message.Contains("No frame", StringComparison.OrdinalIgnoreCase)));
}
