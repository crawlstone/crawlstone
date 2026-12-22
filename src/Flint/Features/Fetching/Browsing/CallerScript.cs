using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Flint.Features.Fetching.Browsing;

/// <summary>
/// Runs a caller's scripts in a world of their own: they see the page's elements, not its variables. A script can
/// change everything in that world, so what brings its result to Flint was made there before the first one ran.
/// </summary>
internal sealed partial class CallerScript(IPage page, ICDPSession session, NetworkClock clock)
{
    private const string World = "caller";

    private const int MostCharacters = 1_000_000;

    // Answers put a few levels around it, and both Flint and most clients stop at 64
    private const int MostLevels = 50;

    // A page that keeps on navigating never has a world to run in
    private const int Attempts = 5;

    private const string Threw = "threw";

    private const string TooLong = "tooLong";

    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(50);

    // What `typeof` says, and `null`
    private static readonly HashSet<string> Types =
        ["undefined", "null", "boolean", "number", "bigint", "string", "symbol", "function", "object"];

    // Measured in the page, so no flood crosses to Flint; strict, or a script finds it through the call stack
    private const string Prepare =
        """
        () => {
            'use strict';
            const evaluate = eval;
            const { stringify } = JSON;
            const { is } = Object;
            let outcome = null;

            const perform = async (source, most) => {
                try {
                    const value = await evaluate(source);
                    const type = is(value, null) ? 'null' : typeof value;
                    const json = stringify(value);
                    outcome = json === undefined ? type : json.length > most ? 'tooLong' : `${type}:${json}`;
                } catch {
                    outcome = 'threw';
                }
            };

            return {
                __proto__: null,
                start: (source, most) => { outcome = null; perform(source, most); },
                take: () => outcome
            };
        }
        """;

    private const string Start = "function (source, most) { this.start(source, most); }";

    private const string Take = "function () { return this.take(); }";

    private (int World, string Runner)? _prepared;

    /// <summary>The script's result, or a `ScriptFailedException` when it has none that can be passed on.</summary>
    public async Task<ScriptOutput> RunAsync(string source, CancellationToken cancellationToken)
    {
        var runner = await PrepareAsync();

        try
        {
            return OutputOf(await PerformAsync(runner, source, cancellationToken));
        }
        catch (PlaywrightException exception) when (!page.IsClosed && IsOfNavigation(exception))
        {
            // It left the page, which takes the result with it and is no reason to run it again
            return new ScriptOutput("undefined", Value: null);
        }
    }

    private async Task<string> PrepareAsync()
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await TryPrepareAsync();
            }
            catch (PlaywrightException exception) when (
                attempt < Attempts && !page.IsClosed && IsOfNavigation(exception))
            {
                // The script has not run yet, and the next page has a world too
            }
        }
    }

    private async Task<string> TryPrepareAsync()
    {
        var world = await IsolatedWorld.CreateAsync(session, World);
        if (_prepared is { } prepared && prepared.World == world) return prepared.Runner;

        var call = new Dictionary<string, object>
        {
            ["functionDeclaration"] = Prepare,
            ["executionContextId"] = world
        };

        var answer = await session.SendAsync("Runtime.callFunctionOn", call);
        var runner = answer!.Value
            .GetProperty("result")
            .GetProperty("objectId")
            .GetString()!;

        _prepared = (world, runner);

        return runner;
    }

    // Chrome could wait for the script itself, but asks the world's own `Promise` then, which may be the script's
    private async Task<JsonElement> PerformAsync(string runner, string source, CancellationToken cancellationToken)
    {
        await CallAsync(runner, Start, source, MostCharacters);

        while (true)
        {
            var outcome = await CallAsync(runner, Take);
            if (outcome.ValueKind is not JsonValueKind.Null) return outcome;

            await Task.Delay(Pause, clock.Provider, cancellationToken);
        }
    }

    private async Task<JsonElement> CallAsync(string runner, string function, params object[] arguments)
    {
        var call = new Dictionary<string, object>
        {
            ["functionDeclaration"] = function,
            ["objectId"] = runner,
            ["arguments"] = arguments.Select(argument => new { value = argument }).ToArray(),
            ["returnByValue"] = true,
            ["userGesture"] = true
        };

        var answer = await session.SendAsync("Runtime.callFunctionOn", call);

        return answer!.Value.GetProperty("result").TryGetProperty("value", out var value)
            ? value
            : default;
    }

    private static ScriptOutput OutputOf(JsonElement outcome)
    {
        if (outcome.ValueKind is not JsonValueKind.String) throw Unreadable();

        var text = outcome.GetString()!;
        if (text is Threw) throw new ScriptFailedException("threw an error");
        if (text is TooLong || text.Length > MostCharacters + 1 + Types.Max(type => type.Length))
            throw new ScriptFailedException("returned more than 1 MB");

        var parts = text.Split(':', 2);
        if (!Types.Contains(parts[0])) throw Unreadable();

        var value = parts.Length > 1
            ? Parse(parts[1])
            : (JsonElement?)null;

        return new ScriptOutput(parts[0], value);
    }

    private static JsonElement Parse(string json)
    {
        // The parser takes it, and whoever reads that string later fails
        if (HalfCharacter().IsMatch(json)) throw new ScriptFailedException("returned text that is not valid Unicode");

        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = MostLevels });

            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            throw new ScriptFailedException($"returned a value nested more than {MostLevels} levels deep");
        }
    }

    private static ScriptFailedException Unreadable() => new("returned something Flint cannot pass on");

    // Chrome writes half of a surrogate pair as an escape, and a whole one as it is
    [GeneratedRegex(@"(?<!\\)(\\\\)*\\ud[89a-f]")]
    private static partial Regex HalfCharacter();

    private static bool IsOfNavigation(PlaywrightException exception) =>
        exception.Message.Contains("context was destroyed", StringComparison.OrdinalIgnoreCase)
        || exception.Message.Contains("navigated", StringComparison.OrdinalIgnoreCase)
        || exception.Message.Contains("Cannot find context", StringComparison.OrdinalIgnoreCase)
        || exception.Message.Contains("Could not find object", StringComparison.OrdinalIgnoreCase);
}
