using System.Text.Json;
using Microsoft.Playwright;

namespace Flint.Features.Fetching.Browsing;

/// <summary>Runs a caller's script in a world of its own: it sees the page's elements, not its variables.</summary>
internal sealed class CallerScript(IPage page, ICDPSession session)
{
    private const string World = "caller";

    private const int MostCharacters = 1_000_000;

    // The result is measured in the page, so that a flood of it never crosses to Flint
    private const string Run =
        """
        async (source, most) => {
            const value = await (0, eval)(source);
            const json = JSON.stringify(value);
            if (json !== undefined && json.length > most) return { tooLong: true };
            return { type: Object.is(value, null) ? 'null' : typeof value, json };
        }
        """;

    /// <summary>The script's result, or null when it is more than a result may be.</summary>
    public async Task<ScriptOutput?> RunAsync(string source)
    {
        try
        {
            return await EvaluateAsync(source);
        }
        catch (PlaywrightException exception) when (!page.IsClosed && IsOfNavigation(exception))
        {
            // It left the page, which takes the result with it and is no reason to run it again
            return new ScriptOutput("undefined", Value: null);
        }
    }

    private async Task<ScriptOutput?> EvaluateAsync(string source)
    {
        var world = await IsolatedWorld.CreateAsync(session, World);
        var call = new Dictionary<string, object>
        {
            ["functionDeclaration"] = Run,
            ["executionContextId"] = world,
            ["arguments"] = new object[] { new { value = source }, new { value = MostCharacters } },
            ["returnByValue"] = true,
            ["awaitPromise"] = true,
            ["userGesture"] = true
        };

        var answer = await session.SendAsync("Runtime.callFunctionOn", call);
        if (answer!.Value.TryGetProperty("exceptionDetails", out _))
            throw new PlaywrightException(ScriptThrew);

        return OutputOf(answer.Value.GetProperty("result").GetProperty("value"));
    }

    public const string ScriptThrew = "The script threw an error";

    private static ScriptOutput? OutputOf(JsonElement result)
    {
        if (result.TryGetProperty("tooLong", out _)) return null;

        var value = result.TryGetProperty("json", out var json)
            ? Parse(json.GetString()!)
            : (JsonElement?)null;

        return new ScriptOutput(result.GetProperty("type").GetString()!, value);
    }

    private static JsonElement Parse(string json)
    {
        using var document = JsonDocument.Parse(json);

        return document.RootElement.Clone();
    }

    private static bool IsOfNavigation(PlaywrightException exception) =>
        exception.Message.Contains("context was destroyed", StringComparison.OrdinalIgnoreCase)
        || exception.Message.Contains("navigated", StringComparison.OrdinalIgnoreCase)
        || exception.Message.Contains("Cannot find context", StringComparison.OrdinalIgnoreCase);
}
