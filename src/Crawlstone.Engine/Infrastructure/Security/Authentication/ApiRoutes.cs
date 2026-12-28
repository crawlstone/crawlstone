namespace Crawlstone.Engine.Infrastructure.Security.Authentication;

/// <summary>
/// The paths a program calls with a key, where a dashboard session counts for nothing.
/// </summary>
public static class ApiRoutes
{
    /// <summary>
    /// The prefix of the Firecrawl compatible API, whose clients know the bearer header alone.
    /// </summary>
    public static readonly PathString Compat = "/v2";

    private static readonly PathString[] Prefixes = ["/api", Compat, "/files", "/openapi"];

    public static bool IsApi(HttpRequest request) =>
        Prefixes.Any(prefix => request.Path.StartsWithSegments(prefix));
}
