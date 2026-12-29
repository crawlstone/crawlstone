using Microsoft.Extensions.Primitives;

namespace Crawlstone.Engine.Infrastructure.Security.Authentication;

/// <summary>
/// Where a request carries its key: <c>Authorization: Bearer</c>, or <c>X-Api-Key</c> outside <c>/v2</c>.
/// A WebSocket of an endpoint with <see cref="SocketKeyAttribute"/> may have it as its subprotocol.
/// </summary>
public static class ApiKeyHeaders
{
    public const string Name = "X-Api-Key";

    public const string BearerPrefix = "Bearer ";

    /// <summary>
    /// The key as it was sent, whatever it holds, <c>null</c> without one.
    /// </summary>
    public static string? ReadFrom(HttpRequest request)
    {
        var bearer = SingleOf(request.Headers.Authorization);
        if (bearer is not null && bearer.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
            return bearer[BearerPrefix.Length..];

        if (SocketKeyAttribute.IsAskedBy(request)) return SingleOf(request.Headers.SecWebSocketProtocol);

        return request.Path.StartsWithSegments(ApiRoutes.Compat)
            ? null
            : SingleOf(request.Headers[Name]);
    }

    // Two keys in one request are none, since it isn't said which of them counts
    private static string? SingleOf(StringValues values) =>
        values.Count == 1
            ? values[0]
            : null;
}
