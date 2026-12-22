using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Flint.Features.Fetching.Browsing;

/// <summary>
/// Runs a caller's scripts in a world of their own: they see the page's elements, not its variables. A script can
/// change everything in that world, so what brings its result to Flint was made there before the first one ran.
/// </summary>
internal sealed partial class CallerScript
{
    private const string World = "caller";

    // Tells Flint at once that a script begins, even when the page leaves before it can answer
    private const string Beginning = "flintBegins";

    private const int MostCharacters = 1_000_000;

    // Answers put a few levels around it, and both Flint and most clients stop at 64
    private const int MostLevels = 50;

    // A page that keeps on navigating never has a world to run in
    private const int Attempts = 5;

    private const string Threw = "threw";

    private const string TooLong = "tooLong";

    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(50);

    // Chrome had passed the call on when the page left. With any other message nothing of the call has run
    private const string CutOff = "target navigated";

    private static readonly string[] Navigations =
    [
        CutOff,
        "No frame",
        "Cannot find context",
        "Could not find object",
        "context was destroyed",
        "same JavaScript world"
    ];

    // What `typeof` says, and `null`
    private static readonly HashSet<string> Types =
        ["undefined", "null", "boolean", "number", "bigint", "string", "symbol", "function", "object"];

    // Measured in the page, so no flood crosses to Flint; strict, or a script finds it through the call stack
    private const string Prepare =
        $$"""
        () => {
            'use strict';
            const begins = globalThis.{{Beginning}};
            delete globalThis.{{Beginning}};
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
                start: (run, source, most) => { outcome = null; begins(run); perform(source, most); },
                take: () => outcome
            };
        }
        """;

    private const string Start = "function (runner, run, source, most) { runner.start(run, source, most); }";

    private const string Take = "function (runner) { return runner.take(); }";

    private readonly IPage _page;

    private readonly ICDPSession _session;

    private readonly NetworkClock _clock;

    private string? _runner;

    private string? _begun;

    private int _run;

    public CallerScript(IPage page, ICDPSession session, NetworkClock clock)
    {
        _page = page;
        _clock = clock;
        _session = session;

        session.Event("Runtime.bindingCalled").OnEvent += (_, call) =>
            _begun = call?.GetProperty("payload").GetString();
    }

    // Told ahead of whatever becomes of the call that started it
    private bool HasBegun => _begun == $"{_run}";

    /// <summary>The script's result, or a `ActionFailedException` when it has none that can be passed on.</summary>
    public async Task<ScriptOutput> RunAsync(string source, CancellationToken cancellationToken)
    {
        _run++;

        try
        {
            var world = await StartAsync(source);
            var outcome = await TakeAsync(world, cancellationToken);

            return OutputOf(outcome);
        }
        catch (PlaywrightException exception) when (HasBegun && !_page.IsClosed && IsOfNavigation(exception))
        {
            // It left the page, which takes the result with it and is no reason to run it again
            return new ScriptOutput("undefined", Value: null);
        }
    }

    // The world it runs in
    private async Task<int> StartAsync(string source)
    {
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            if (await TryStartAsync(source) is { } world) return world;

            // Nothing of the script has run, and the next page has a world too
            _runner = null;
        }

        throw new ActionFailedException("found no page that stayed long enough to run it");
    }

    // Null when the page left before the script could begin
    private async Task<int?> TryStartAsync(string source)
    {
        var isPassedOn = false;

        try
        {
            _runner ??= await MakeRunnerAsync();
            if (_runner is null) return null;

            var world = await IsolatedWorld.CreateAsync(_session, World);
            isPassedOn = true;
            await CallAsync(world, Start, $"{_run}", source, MostCharacters);

            return world;
        }
        catch (PlaywrightException exception) when (!HasBegun && !_page.IsClosed && IsOfNavigation(exception))
        {
            // The page may have begun it all the same, and a second time it could send a form again
            if (isPassedOn && IsCutOff(exception))
                throw new ActionFailedException("was cut off by a page that left, and may not have run");

            return null;
        }
    }

    // Null when the page left meanwhile, and a world of the next one that has the same number changed the language
    private async Task<string?> MakeRunnerAsync()
    {
        var binding = new Dictionary<string, object>
        {
            ["name"] = Beginning,
            ["executionContextName"] = World
        };

        var world = await IsolatedWorld.CreateAsync(_session, World);
        await _session.SendAsync("Runtime.addBinding", binding);

        var call = new Dictionary<string, object>
        {
            ["functionDeclaration"] = Prepare,
            ["executionContextId"] = world
        };

        var answer = await _session.SendAsync("Runtime.callFunctionOn", call);

        return answer!.Value.GetProperty("result").TryGetProperty("objectId", out var runner)
            ? runner.GetString()
            : null;
    }

    // Chrome could wait for the script itself, but asks the world's own `Promise` then, which may be the script's
    private async Task<JsonElement> TakeAsync(int world, CancellationToken cancellationToken)
    {
        while (true)
        {
            var outcome = await CallAsync(world, Take);
            if (outcome.ValueKind is not JsonValueKind.Null) return outcome;

            await Task.Delay(Pause, _clock.Provider, cancellationToken);
        }
    }

    // Another site's world can have the same number, but Chrome refuses a runner that was made elsewhere
    private async Task<JsonElement> CallAsync(int world, string function, params object[] values)
    {
        var runner = new { objectId = _runner };
        var arguments = values.Select(object (value) => new { value });

        var call = new Dictionary<string, object>
        {
            ["functionDeclaration"] = function,
            ["executionContextId"] = world,
            ["arguments"] = arguments.Prepend(runner).ToArray(),
            ["returnByValue"] = true,
            ["userGesture"] = true
        };

        var answer = await _session.SendAsync("Runtime.callFunctionOn", call);

        return answer!.Value.GetProperty("result").TryGetProperty("value", out var value)
            ? value
            : default;
    }

    private static ScriptOutput OutputOf(JsonElement outcome)
    {
        if (outcome.ValueKind is not JsonValueKind.String) throw Unreadable();

        var text = outcome.GetString()!;
        if (text is Threw) throw new ActionFailedException("threw an error");
        if (text is TooLong || text.Length > MostCharacters + 1 + Types.Max(type => type.Length))
            throw new ActionFailedException("returned more than 1 MB");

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
        if (HalfCharacter().IsMatch(json)) throw new ActionFailedException("returned text that is not valid Unicode");

        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = MostLevels });

            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            throw new ActionFailedException($"returned a value nested more than {MostLevels} levels deep");
        }
    }

    private static ActionFailedException Unreadable() => new("returned something Flint cannot pass on");

    // Chrome writes half of a surrogate pair as an escape, and a whole one as it is
    [GeneratedRegex(@"(?<!\\)(\\\\)*\\ud[89a-f]")]
    private static partial Regex HalfCharacter();

    private static bool IsOfNavigation(PlaywrightException exception) =>
        Navigations.Any(part => exception.Message.Contains(part, StringComparison.OrdinalIgnoreCase));

    private static bool IsCutOff(PlaywrightException exception) =>
        exception.Message.Contains(CutOff, StringComparison.OrdinalIgnoreCase);
}
