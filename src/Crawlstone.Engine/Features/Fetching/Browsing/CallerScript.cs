using System.Text.Json;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>
/// Runs a caller's scripts in a world of their own: they see the page's elements, not its variables. A script can
/// change everything in that world, so what brings its result to Crawlstone was made there before the first one ran.
/// </summary>
internal sealed class CallerScript
{
    private const string World = "caller";

    // Tells Crawlstone at once that a script begins, even when the page leaves before it can answer
    private const string Beginning = "crawlstoneBegins";

    // Tells Crawlstone what the script itself begins to load, as opposed to the page
    private const string Leading = "crawlstoneScriptLeads";

    // A page that keeps on navigating never has a world to run in
    private const int Attempts = 5;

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

    // Measured in the page, so no flood crosses to Crawlstone; strict, or a script finds it through the call stack
    private const string Prepare =
        $$"""
        () => {
            'use strict';
            const begins = globalThis.{{Beginning}};
            const leads = globalThis.{{Leading}};
            delete globalThis.{{Beginning}};
            delete globalThis.{{Leading}};
            const evaluate = eval;
            const { stringify } = JSON;
            const { is } = Object;
            const { apply } = Reflect;
            const { isWellFormed, slice } = String.prototype;
            const { exec, test } = RegExp.prototype;
            let outcome = null;
            let form = null;

            // Whatever the script runs, also later, has this function's name on the stack
            const Trace = Error;
            Trace.stackTraceLimit = 200;
            const isOwn = () => apply(test, /eval at perform /, [new Trace().stack]);

            // A form is sent only after the script has gone on
            const wait = setTimeout;
            addEventListener('formdata', event => {
                if (!isOwn()) return;
                form = event.target;
                wait(() => wait(() => { form = null; }));
            }, true);
            navigation.addEventListener('navigate', event => {
                const source = event.sourceElement;
                const isOfForm = form && source && (source === form || source.form === form);
                const { destination } = event;
                if (destination.sameDocument || event.downloadRequest) return;
                if (isOwn() || isOfForm) leads(destination.url);
            });

            const Wrapped = (async () => {}).constructor;

            // Only read, never run: what stands as a function's body can't close the block around it
            const needsFunction = source => {
                if (!apply(test, /\breturn\b/, [source])) return false;
                try { new Wrapped(source); } catch { return false; }
                try {
                    evaluate(`if (0) {\n${source}\n}`);
                    return false;
                } catch (error) {
                    // With both, the parser may stumble over an `await` of the script first
                    const ofFunctions = /^(Illegal return|await is only valid|Unexpected reserved word)/;
                    return apply(test, ofFunctions, [error.message]);
                }
            };

            // The kind and the line alone: the words may hold what the script was given
            const told = (error, before) => {
                try {
                    const line = apply(exec, /eval at perform [^\n]*, <anonymous>:(\d+)/, [`${error.stack}`])?.[1] ?? 0;
                    return apply(slice, `${error.name}:${line > before ? line - before : 0}`, [0, 100]);
                } catch { return ''; }
            };

            const perform = async (source, most) => {
                const isWrapped = needsFunction(source);
                try {
                    const value = await evaluate(isWrapped ? `(async () => {\n${source}\n})()` : source);
                    const type = is(value, null) ? 'null' : typeof value;
                    const json = stringify(value);
                    outcome = json === undefined ? type
                        : json.length > most ? '{{ScriptOutcome.TooLong}}'
                        : !apply(isWellFormed, json, []) ? '{{ScriptOutcome.Garbled}}'
                        : `${type}:${json}`;
                } catch (error) {
                    outcome = '{{ScriptOutcome.Threw}}' + told(error, isWrapped ? 1 : 0);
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

        session.Event("Runtime.bindingCalled").OnEvent += (_, call) => OnCalled(call!.Value);
    }

    private void OnCalled(JsonElement call)
    {
        var told = call.GetProperty("payload").GetString()!;

        switch (call.GetProperty("name").GetString())
        {
            case Beginning:
                _begun = told;
                break;

            case Leading:
                Lead(told);
                break;
        }
    }

    /// <summary>Asked on each page right before a script starts there; it throws when the script must not.</summary>
    public Action<CancellationToken> Check { private get; init; } = token => token.ThrowIfCancellationRequested();

    /// <summary>Told each address a script begins to load, in the page itself.</summary>
    public Action<string> Lead { private get; init; } = _ => { };

    // Told ahead of whatever becomes of the call that started it
    private bool HasBegun => _begun == $"{_run}";

    /// <summary>The script's result, or a `ActionFailedException` when it has none that can be passed on.</summary>
    public async Task<ScriptOutput> RunAsync(string source, CancellationToken cancellationToken)
    {
        _run++;

        try
        {
            var world = await StartAsync(source, cancellationToken);
            var outcome = await TakeAsync(world, cancellationToken);

            return ScriptOutcome.Read(outcome);
        }
        catch (PlaywrightException exception) when (HasBegun && !_page.IsClosed && IsOfNavigation(exception))
        {
            // It left the page, which takes the result with it and is no reason to run it again
            return new ScriptOutput("undefined", Value: null);
        }
    }

    // The world it runs in
    private async Task<int> StartAsync(string source, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await TryStartAsync(source, cancellationToken) is { } world) return world;

            // Nothing of the script has run, and the next page has a world too
            _runner = null;
        }

        throw new ActionFailedException("found no page that stayed long enough to run it");
    }

    // Null when the page left before the script could begin
    private async Task<int?> TryStartAsync(string source, CancellationToken cancellationToken)
    {
        var isPassedOn = false;

        try
        {
            _runner ??= await MakeRunnerAsync();
            if (_runner is null) return null;

            var world = await IsolatedWorld.CreateAsync(_session, World);

            // The runner is of this page alone, so the script starts here or not at all
            Check(cancellationToken);
            isPassedOn = true;
            await CallAsync(world, Start, $"{_run}", source, ScriptOutcome.MostCharacters);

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
        var world = await IsolatedWorld.CreateAsync(_session, World);
        await IsolatedWorld.BindAsync(_session, World, Beginning);
        await IsolatedWorld.BindAsync(_session, World, Leading);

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

    private static bool IsOfNavigation(PlaywrightException exception) =>
        Navigations.Any(part => exception.Message.Contains(part, StringComparison.OrdinalIgnoreCase));

    private static bool IsCutOff(PlaywrightException exception) =>
        exception.Message.Contains(CutOff, StringComparison.OrdinalIgnoreCase);
}
