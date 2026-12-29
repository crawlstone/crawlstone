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

    // The versions Firecrawl shut down, whose old clients read its errors too
    private static readonly PathString[] Retired = ["/v0", "/v1"];

    private static readonly PathString[] Prefixes = ["/api", Compat, .. Retired, "/files", "/openapi"];

    /// <summary>
    /// Whether a client of Firecrawl asks, of whatever version.
    /// </summary>
    public static bool IsCompat(HttpRequest request) =>
        request.Path.StartsWithSegments(Compat) || Retired.Any(prefix => request.Path.StartsWithSegments(prefix));

    public static bool IsApi(HttpRequest request) =>
        Prefixes.Any(prefix => request.Path.StartsWithSegments(prefix));
}
