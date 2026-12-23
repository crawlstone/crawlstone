using Microsoft.JSInterop;

namespace Crawlstone.Components.Ui.Primitives;

/// <summary>
/// One isolated JavaScript module of a component: imported on first use, the import shared by every later call, and
/// released with the component that owns it, also while the import is still under way. A browser that cannot run a
/// call, or a circuit that is gone, never fails the caller. Calls that wait for the import run in the order they were
/// made only where the caller's context orders them, as a circuit's does.
/// </summary>
internal class JsModule(IJSRuntime js, string path) : IAsyncDisposable
{
    private Task<IJSObjectReference>? _import;

    private bool _disposed;

    /// <summary>Calls a function of the module; false when it did not run.</summary>
    public async Task<bool> InvokeVoidAsync(string identifier, params object?[] arguments)
    {
        if (_disposed) return false;

        try
        {
            var module = await ImportAsync();
            if (_disposed) return false;

            await module.InvokeVoidAsync(identifier, arguments);
            return true;
        }
        catch (Exception exception) when (IsGone(exception))
        {
            // Best effort: the element left with its component or the page with its circuit
            return false;
        }
    }

    /// <summary>What a function of the module returned; <c>Ran</c> is false when it did not run.</summary>
    public async Task<(bool Ran, T? Value)> InvokeAsync<T>(string identifier, params object?[] arguments)
    {
        if (_disposed) return (false, default);

        try
        {
            var module = await ImportAsync();
            if (_disposed) return (false, default);

            var value = await module.InvokeAsync<T>(identifier, arguments);
            return (true, value);
        }
        catch (Exception exception) when (IsGone(exception))
        {
            // Best effort: the element left with its component or the page with its circuit
            return (false, default);
        }
    }

    public ValueTask DisposeAsync()
    {
        if (_disposed) return ValueTask.CompletedTask;

        _disposed = true;
        return _import is null
            ? ValueTask.CompletedTask
            : new ValueTask(ReleaseModuleAsync(_import));
    }

    /// <summary>Releases what the module holds in the page, before the module itself goes.</summary>
    protected virtual ValueTask ReleaseAsync(IJSObjectReference module) => ValueTask.CompletedTask;

    /// <summary>A call during release, on the module or on what it returned.</summary>
    protected static async Task CallOnReleaseAsync(
        IJSObjectReference reference, string identifier, params object?[] arguments)
    {
        try
        {
            await reference.InvokeVoidAsync(identifier, arguments);
        }
        catch (Exception exception) when (IsGone(exception))
        {
            // Best effort, what it held is gone with the page either way
        }
    }

    // A failed import is forgotten, so the next call tries again
    private async Task<IJSObjectReference> ImportAsync()
    {
        Task<IJSObjectReference>? import = null;
        try
        {
            import = _import ??= js.InvokeAsync<IJSObjectReference>("import", path).AsTask();
            return await import;
        }
        catch (Exception exception) when (IsGone(exception))
        {
            if (_import == import) _import = null;
            throw;
        }
    }

    private async Task ReleaseModuleAsync(Task<IJSObjectReference> import)
    {
        try
        {
            await using var module = await import;
            await ReleaseAsync(module);
        }
        catch (Exception exception) when (IsGone(exception))
        {
            // Best effort, what the module held is gone with the page either way
        }
    }

    /// <summary>Whether a call failed because the element, the page or the circuit is no longer there.</summary>
    internal static bool IsGone(Exception exception) =>
        exception is JSException or JSDisconnectedException or TaskCanceledException;
}
