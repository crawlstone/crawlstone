using System.Text.Json;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Tests.Features.Fetching.Browsing.Support;

// Does something to the page just before it gets a call that is named like the text or holds it, and again once the
// call is on its way; only for the first of them, unless told otherwise
public sealed class InterruptedSession(ICDPSession session, string text, Func<Task> before, Action after)
    : ICDPSession
{
    // Of how many such calls it does so
    public int Times { get; init; } = 1;

    // How often such a call went out
    public int Starts { get; private set; }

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
        if (!IsMeant(method, args) || ++Starts > Times) return await session.SendAsync(method, args, options);

        await before();
        var sending = session.SendAsync(method, args, options);

        // Chrome itself answers this one, once it has passed the call on
        await session.SendAsync("Target.getTargetInfo");
        after();

        return await sending;
    }

    public ICDPSessionEvent Event(string eventName) => session.Event(eventName);

    public Task DetachAsync() => session.DetachAsync();

    public ValueTask DisposeAsync() => session.DisposeAsync();

    private bool IsMeant(string method, Dictionary<string, object>? args) =>
        method == text
        || (args is not null && JsonSerializer.Serialize(args).Contains($"{JsonEncodedText.Encode(text)}"));
}
