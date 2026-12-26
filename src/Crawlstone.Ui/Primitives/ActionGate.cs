namespace Crawlstone.Ui.Primitives;

// Lets an action start once: closed while it runs and until the browser showed the component's render after it
internal sealed class ActionGate(Action render) : IDisposable
{
    private static readonly object OnlyAction = new();

    // The closed actions, each with the render that opens it once the browser showed it; null while it runs
    private readonly Dictionary<object, int?> _closed = [];

    private int _begun;

    private int _shown;

    private bool _disposed;

    // Runs the component's only action, unless it runs or its outcome doesn't show yet
    public Task RunAsync(Func<Task> action) => RunAsync(OnlyAction, action);

    // Runs the action of this key, unless it runs or its outcome doesn't show yet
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

    // Call this first in the markup, and RenderShown from OnAfterRender: by then clicks from before have arrived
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

    // The component calls it as it is disposed
    public void Dispose() => _disposed = true;
}
