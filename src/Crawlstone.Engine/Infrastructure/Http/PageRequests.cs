using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Infrastructure.Http;

/// <summary>
/// Tells a browser asking for a page, a <c>GET</c> or <c>HEAD</c> outside the APIs, from other requests.
/// </summary>
public static class PageRequests
{
    // The native API, the compat facade and the files answer a program, not a browser
    private static readonly PathString[] ApiPrefixes = ["/api", "/v0", "/v1", "/v2", "/files", "/openapi"];

    public static bool IsPage(HttpRequest request) =>
        !ApiPrefixes.Any(prefix => request.Path.StartsWithSegments(prefix))
        && (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method));
}
