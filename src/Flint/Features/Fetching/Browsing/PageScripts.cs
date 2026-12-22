using System.Text.Json;
using Microsoft.Playwright;

namespace Flint.Features.Fetching.Browsing;

/// <summary>
/// Runs Flint's own scripts beside those of the page: they see its elements, but nothing of what its scripts
/// changed in the language, which old libraries and hostile pages do.
/// </summary>
internal sealed class PageScripts(ICDPSession session)
{
    private const string World = "flint";

    // A page that keeps on navigating is taken where it is, or not at all
    private const int Attempts = 5;

    // Playwright's own wait never ends for a page whose script leaves for a file or for nothing while it loads
    private const string Elements =
        """
        () => document.readyState !== 'loading'
            || new Promise(resolve => document.addEventListener('DOMContentLoaded', () => resolve(true)))
        """;

    /// <summary>Waits until the elements of the page are there.</summary>
    public Task WaitForElementsAsync() => RunAsync<bool>(Elements);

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
        RunAsync<T>(waits: true, function, arguments);

    /// <summary>The same on a page whose elements may still be on their way.</summary>
    public Task<T?> RunNowAsync<T>(string function) => RunAsync<T>(waits: false, function, []);

    private async Task<T?> RunAsync<T>(bool waits, string function, object[] arguments)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                if (waits) await TryRunAsync<bool>(Elements, []);
                return await TryRunAsync<T>(function, arguments);
            }
            catch (PlaywrightException exception) when (attempt < Attempts && IsInterruption(exception))
            {
                // The next page has its own elements to wait for
            }
        }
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
