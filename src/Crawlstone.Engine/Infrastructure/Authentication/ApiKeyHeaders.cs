using Microsoft.Extensions.Primitives;

namespace Crawlstone.Engine.Infrastructure.Authentication;

// Where a request carries its key: `Authorization: Bearer`, or `X-Api-Key` outside the compat facade
public static class ApiKeyHeaders
{
    public const string Name = "X-Api-Key";

    public const string BearerPrefix = "Bearer ";

    // The text as it was sent, whatever it holds
    public static string? ReadFrom(HttpRequest request)
    {
        var bearer = SingleOf(request.Headers.Authorization);
        if (bearer is not null && bearer.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
            return bearer[BearerPrefix.Length..];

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
