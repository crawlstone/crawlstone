using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Infrastructure.Http;

// A browser asking for a page, a GET or HEAD outside the APIs, where the host has pages: see IHostPages
public static class PageRequests
{
    // The native API, the compat facade and the files answer a program, not a browser
    private static readonly PathString[] ApiPrefixes = ["/api", "/v2", "/files", "/openapi"];

    public static bool IsPage(HttpRequest request) =>
        !ApiPrefixes.Any(prefix => request.Path.StartsWithSegments(prefix))
        && (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method));
}
