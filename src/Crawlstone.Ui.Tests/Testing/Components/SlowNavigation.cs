using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Ui.Tests.Testing.Components;

/// <summary>
/// A browser over a slow line, with the script of FilterAddress: what is asked of it and what it tells stay on their
/// way until <see cref="DeliverAll"/>.
/// </summary>
public sealed class SlowNavigation : NavigationManager
{
    private const string Host = "http://localhost";

    private readonly Queue<Action> _toBrowser = [];

    private readonly Queue<Action> _toServer = [];

    public SlowNavigation(string path)
    {
        Shown = path;
        Initialize($"{Host}/", Host + path);
    }

    /// <summary>Where the browser stands, whether the page knows it yet or not.</summary>
    public string Shown { get; private set; }

    public IJSRuntime Scripts => new Script(this);

    /// <summary>How often the script says no, wherever the browser is.</summary>
    public int Refusals { get; set; }

    /// <summary>Whether the script itself takes a round trip too.</summary>
    public bool IsScriptSlow { get; set; }

    public bool IsQuiet => _toBrowser.Count == 0 && _toServer.Count == 0;

    /// <summary>A link, or the way back, pressed now.</summary>
    public void PressLink(string path)
    {
        Shown = path;
        _toServer.Enqueue(() =>
        {
            Uri = Host + path;
            NotifyLocationChanged(isInterceptedLink: true);
        });
    }

    /// <summary>What was asked reaches the browser, and what it tells the page.</summary>
    public void Deliver()
    {
        Run(_toBrowser);
        Run(_toServer);
    }

    /// <summary>The line breaks: what is on its way never comes, and nobody hears of it.</summary>
    public void LoseEverything()
    {
        _toBrowser.Clear();
        _toServer.Clear();
    }

    public void DeliverAll()
    {
        while (!IsQuiet) Deliver();
    }

    protected override void NavigateToCore(string uri, NavigationOptions options) =>
        _toBrowser.Enqueue(() => PressLink(ToAbsoluteUri(uri).PathAndQuery));

    private static void Run(Queue<Action> messages)
    {
        for (var left = messages.Count; left > 0; left--) messages.Dequeue()();
    }

    private ValueTask<TValue> Import<TValue>(object script)
    {
        if (!IsScriptSlow) return ValueTask.FromResult((TValue)script);

        var import = new TaskCompletionSource<TValue>();
        _toBrowser.Enqueue(() => _toServer.Enqueue(() => import.SetResult((TValue)script)));

        return new ValueTask<TValue>(import.Task);
    }

    private ValueTask<TValue> Replace<TValue>(string from, string to)
    {
        var answer = new TaskCompletionSource<TValue>();
        _toBrowser.Enqueue(() =>
        {
            var isThere = Refusals-- <= 0 && (Host + Shown == from || Host + Shown == to);
            if (isThere && Host + Shown != to) PressLink(new Uri(to).PathAndQuery);
            _toServer.Enqueue(() => answer.SetResult((TValue)(object)isThere));
        });

        return new ValueTask<TValue>(answer.Task);
    }

    private sealed class Script(SlowNavigation browser) : IJSRuntime, IJSObjectReference
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
            identifier == "import"
                ? browser.Import<TValue>(this)
                : browser.Replace<TValue>((string)args![0]!, (string)args[1]!);

        public ValueTask<TValue> InvokeAsync<TValue>(
            string identifier, CancellationToken cancellationToken, object?[]? args) =>
            browser.Replace<TValue>((string)args![0]!, (string)args[1]!);

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
