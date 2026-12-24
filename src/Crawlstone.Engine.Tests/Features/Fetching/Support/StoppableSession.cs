using System.Text.Json;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Tests.Features.Fetching.Support;

// Takes every order, and lets a test do something in the moment one to stop the page comes
public sealed class StoppableSession(Action onStop) : ICDPSession
{
    private readonly TaskCompletionSource _stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Stopped => _stopped.Task;

    public event EventHandler<ICDPSession> Close
    {
        add { }
        remove { }
    }

    public event EventHandler<CDPEvent> AnyEvent
    {
        add { }
        remove { }
    }

    public Task<JsonElement?> SendAsync(
        string method, Dictionary<string, object>? args = null, CDPSessionSendOptions? options = null)
    {
        if (method is "Page.stopLoading")
        {
            onStop();
            _stopped.TrySetResult();
        }

        return Task.FromResult<JsonElement?>(null);
    }

    public ICDPSessionEvent Event(string eventName) => throw new NotSupportedException();

    public Task DetachAsync() => Task.CompletedTask;

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
