namespace Crawlstone.Engine.Infrastructure.Authentication;

// The paths a program calls with a key, where a dashboard session counts for nothing
public static class ApiRoutes
{
    // Firecrawl's facade, whose clients know the bearer header alone
    public static readonly PathString Compat = "/v2";

    private static readonly PathString[] Prefixes = ["/api", Compat, "/files", "/openapi"];

    public static bool IsApi(HttpRequest request) =>
        Prefixes.Any(prefix => request.Path.StartsWithSegments(prefix));
}
