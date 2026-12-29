namespace Crawlstone.Engine.Infrastructure.Security.Authentication;

/// <summary>
/// Marks an endpoint whose WebSocket may bring the key as its subprotocol.
/// </summary>
// A browser can't send a header with a WebSocket, so Firecrawl's JavaScript SDK sends the key this way
[AttributeUsage(AttributeTargets.Method)]
public class SocketKeyAttribute : Attribute
{
    /// <summary>
    /// Whether the request asks such an endpoint for a WebSocket.
    /// </summary>
    public static bool IsAskedBy(HttpRequest request) =>
        request.Headers.Upgrade.ToString().Equals("websocket", StringComparison.OrdinalIgnoreCase)
        && request.HttpContext.GetEndpoint()?.Metadata.GetMetadata<SocketKeyAttribute>() is not null;
}
