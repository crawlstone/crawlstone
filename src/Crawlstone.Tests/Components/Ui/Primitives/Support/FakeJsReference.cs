using System.Collections.Concurrent;
using Microsoft.JSInterop;

namespace Crawlstone.Tests.Components.Ui.Primitives.Support;

// A module or an object of one: notes its calls, answers with what the test set up and can fail or be held
internal sealed class FakeJsReference
{
    // Calls may arrive from several threads where no circuit orders them
    private readonly ConcurrentQueue<string> _calls = [];

    private readonly Dictionary<string, Task<object?>> _answers = [];

    public FakeJsReference() => Reference = new Forwarding(this);

    public IJSObjectReference Reference { get; }

    public IReadOnlyList<string> Calls => [.. _calls];

    public bool IsDisposed { get; private set; }

    public Exception? Failure { get; set; }

    public void Answer(string identifier, Task<object?> answer) => _answers[identifier] = answer;

    private async Task<TValue> CallAsync<TValue>(string identifier)
    {
        _calls.Enqueue(identifier);
        if (Failure is not null) throw Failure;

        return _answers.TryGetValue(identifier, out var answer)
            ? (TValue)(await answer)!
            : default!;
    }

    private ValueTask Dispose()
    {
        IsDisposed = true;
        return Failure is null
            ? ValueTask.CompletedTask
            : ValueTask.FromException(Failure);
    }

    private sealed class Forwarding(FakeJsReference fake) : IJSObjectReference
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
            new(fake.CallAsync<TValue>(identifier));

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken token, object?[]? args) =>
            new(fake.CallAsync<TValue>(identifier));

        public ValueTask DisposeAsync() => fake.Dispose();
    }
}
