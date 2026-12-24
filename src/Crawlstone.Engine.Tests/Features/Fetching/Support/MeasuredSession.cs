using System.Text.Json;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Tests.Features.Fetching.Support;

// Tells how much of a page's answers came to Crawlstone, at once and in all
public sealed class MeasuredSession(ICDPSession session) : ICDPSession
{
    public int Largest { get; private set; }

    public long Total { get; private set; }

    public event EventHandler<ICDPSession> Close
    {
        add => session.Close += value;
        remove => session.Close -= value;
    }

    public event EventHandler<CDPEvent> AnyEvent
    {
        add => session.AnyEvent += value;
        remove => session.AnyEvent -= value;
    }

    public async Task<JsonElement?> SendAsync(
        string method, Dictionary<string, object>? args = null, CDPSessionSendOptions? options = null)
    {
        var answer = await session.SendAsync(method, args, options);
        var length = answer?.GetRawText().Length ?? 0;
        Largest = Math.Max(Largest, length);
        Total += length;

        return answer;
    }

    public ICDPSessionEvent Event(string eventName) => session.Event(eventName);

    public Task DetachAsync() => session.DetachAsync();

    public ValueTask DisposeAsync() => session.DisposeAsync();
}
