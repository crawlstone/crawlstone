using System.Net.WebSockets;
using System.Text.Json.Nodes;

namespace Crawlstone.Engine.Tests.Firecrawl.Support;

// The socket of an SDK's watcher
public sealed class JobWatcher(WebSocket socket) : IDisposable
{
    public string? Protocol => socket.SubProtocol;

    public WebSocketCloseStatus? Closed => socket.CloseStatus;

    // The next message, or null once the server has closed
    public async Task<JsonNode?> NextAsync(CancellationToken cancellationToken)
    {
        using var message = new MemoryStream();
        var buffer = new byte[4_096];

        while (true)
        {
            var part = await socket
                .ReceiveAsync(buffer, cancellationToken)
                .WaitAsync(Timeouts.Tracked, TimeProvider.System, cancellationToken);
            if (part.MessageType is WebSocketMessageType.Close) return null;

            message.Write(buffer, 0, part.Count);
            if (part.EndOfMessage) return JsonNode.Parse(message.ToArray());
        }
    }

    public async Task<IReadOnlyList<JsonNode>> RestAsync(CancellationToken cancellationToken)
    {
        var messages = new List<JsonNode>();
        while (await NextAsync(cancellationToken) is { } message) messages.Add(message);

        return messages;
    }

    public void Dispose() => socket.Dispose();
}
