using System.Collections.Concurrent;
using Crawlstone.Engine.Extraction.Models;
using Microsoft.Extensions.AI;

namespace Crawlstone.Engine.Tests.Extraction.Support;

using Reply = Func<CancellationToken, Task<ChatResponse>>;

// A model that says what a test tells it to, in turn, and remembers what it was asked
internal sealed class ScriptedChatClient : IChatClient, IChatClientFactory
{
    private readonly ConcurrentQueue<Reply> _replies = new();

    private readonly ConcurrentQueue<ScriptedCall> _calls = new();

    private readonly ConcurrentQueue<ModelAddress> _addresses = new();

    private readonly TaskCompletionSource _gathered = new();

    private readonly SemaphoreSlim _asked = new(0);

    // To every question the script has no answer for
    private Reply? _otherwise;

    public IReadOnlyList<ScriptedCall> Calls => [.. _calls];

    // Every client that was built
    public IReadOnlyList<ModelAddress> Addresses => [.. _addresses];

    public IChatClient Create(ModelAddress address)
    {
        _addresses.Enqueue(address);

        return this;
    }

    public ScriptedChatClient Says(string text, ChatFinishReason? reason = null) => Says(_ => ReplyOf(text, reason));

    // Answers only once this many calls are under way
    public ScriptedChatClient SaysAmong(int calls, string text) =>
        Says(async ct =>
        {
            if (_calls.Count >= calls) _gathered.TrySetResult();
            await _gathered.Task.WaitAsync(ct);

            return await ReplyOf(text);
        });

    public ScriptedChatClient Fails(Exception exception) => Says(_ => throw exception);

    // As a provider does that doesn't take the request in this form
    public ScriptedChatClient Refuses(int times)
    {
        for (var count = 0; count < times; count++) Fails(ProviderFailure.Of(400));

        return this;
    }

    // From then on to every page, once the gate opens
    public ScriptedChatClient AlwaysSays(string text, Task gate) =>
        Always(async ct =>
        {
            await gate.WaitAsync(ct);

            return await ReplyOf(text);
        });

    public ScriptedChatClient Always(Func<CancellationToken, Task<ChatResponse>> reply)
    {
        _otherwise = reply;

        return this;
    }

    public async Task WaitForCallsAsync(int calls, CancellationToken cancellationToken)
    {
        while (_calls.Count < calls)
        {
            var isAsked = await _asked.WaitAsync(Timeouts.Tracked, cancellationToken);
            isAsked.Should().BeTrue("the model is asked again, after {0} of {1} calls", _calls.Count, calls);
        }
    }

    // Fails in the moment its caller gives up
    public ScriptedChatClient FailsAtTheEnd(Exception exception) =>
        Says(async ct =>
        {
            var given = new TaskCompletionSource();
            await using var registration = ct.Register(given.SetResult);
            await given.Task;

            throw exception;
        });

    public ScriptedChatClient Hangs() =>
        Says(async ct =>
        {
            await new TaskCompletionSource().Task.WaitAsync(ct);
            throw new InvalidOperationException();
        });

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        _calls.Enqueue(new ScriptedCall([.. messages], options!));
        _asked.Release();

        var reply = _replies.TryDequeue(out var next)
            ? next
            : _otherwise ?? throw new InvalidOperationException("The script has no further answer.");

        return reply(cancellationToken);
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }

    private ScriptedChatClient Says(Reply reply)
    {
        _replies.Enqueue(reply);

        return this;
    }

    public static Task<ChatResponse> ReplyOf(string text, ChatFinishReason? reason = null)
    {
        var usage = new UsageDetails
        {
            InputTokenCount = 100,
            OutputTokenCount = 10
        };

        var response = new ChatResponse(new ChatMessage(ChatRole.Assistant, text))
        {
            FinishReason = reason ?? ChatFinishReason.Stop,
            Usage = usage
        };

        return Task.FromResult(response);
    }
}
