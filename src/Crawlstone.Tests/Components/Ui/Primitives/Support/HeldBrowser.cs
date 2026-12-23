using Microsoft.JSInterop;

namespace Crawlstone.Tests.Components.Ui.Primitives.Support;

// A browser whose imports wait until the test lets them through, as over a slow circuit. Its fakes only forward,
// so the test never calls a method of a JS interop type itself, which the BL0016 analyzer takes for interop
internal sealed class HeldBrowser
{
    private readonly List<TaskCompletionSource<IJSObjectReference>> _imports = [];

    public HeldBrowser()
    {
        Runtime = new FakeRuntime(this);
        Module = new FakeJsReference();
    }

    public IJSRuntime Runtime { get; }

    public FakeJsReference Module { get; }

    public int Imports => _imports.Count;

    public void CompleteImports() => _imports.ForEach(import => import.TrySetResult(Module.Reference));

    public void FailImports(Exception exception) => _imports.ForEach(import => import.TrySetException(exception));

    private async Task<TValue> ImportAsync<TValue>()
    {
        var import = new TaskCompletionSource<IJSObjectReference>();
        _imports.Add(import);

        return (TValue)await import.Task;
    }

    private sealed class FakeRuntime(HeldBrowser browser) : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
            new(browser.ImportAsync<TValue>());

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken token, object?[]? args) =>
            new(browser.ImportAsync<TValue>());
    }
}
