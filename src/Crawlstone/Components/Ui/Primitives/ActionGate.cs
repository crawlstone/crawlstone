namespace Crawlstone.Components.Ui.Primitives;

/// <summary>
/// Lets an action of a component start once: closed while the action runs, and after it until the browser showed the
/// component's render that followed. Blazor Server calls <c>OnAfterRender</c> once the browser acknowledged a render,
/// and both directions keep their order, so what was clicked before the outcome showed has arrived by then and is
/// dropped. An action that throws opens it at once. A component with several actions names each by a key. The
/// component calls <see cref="RenderBegins"/> first in its markup, <see cref="RenderShown"/> from
/// <c>OnAfterRender</c>, and disposes the gate with itself, after which nothing starts.
/// </summary>
internal sealed class ActionGate(Action render) : IDisposable
{
    private static readonly object OnlyAction = new();

    // The closed actions, each with the render that opens it once the browser showed it; null while it runs
    private readonly Dictionary<object, int?> _closed = [];

    private int _begun;

    private int _shown;

    private bool _disposed;

    /// <summary>Runs the component's only action, unless it runs or its outcome doesn't show yet.</summary>
    public Task RunAsync(Func<Task> action) => RunAsync(OnlyAction, action);

    /// <summary>Runs the action of this key, unless it runs or its outcome doesn't show yet.</summary>
    public async Task RunAsync(object key, Func<Task> action)
    {
        if (_disposed || !_closed.TryAdd(key, null)) return;

        try
        {
            await action();
        }
        catch
        {
            _closed.Remove(key);
            throw;
        }

        // A render already on its way was built before the outcome, so only one that begins from here on shows it
        _closed[key] = _begun + 1;
        render();
    }

    public void RenderBegins() => _begun++;

    public void RenderShown()
    {
        _shown++;
        var seen = _closed
            .Where(closed => closed.Value <= _shown)
            .Select(closed => closed.Key)
            .ToList();

        seen.ForEach(key => _closed.Remove(key));
    }

    public void Dispose() => _disposed = true;
}
