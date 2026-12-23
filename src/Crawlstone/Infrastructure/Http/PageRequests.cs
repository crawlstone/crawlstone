using Microsoft.AspNetCore.Http;

namespace Crawlstone.Infrastructure.Http;

// A browser asking for a page, a GET or HEAD outside the APIs: the shell answers it, or the provider when signed out
public static class PageRequests
{
    // The native API, the compat facade and the files answer a program, not a browser
    private static readonly PathString[] ApiPrefixes = ["/api", "/v2", "/files", "/openapi"];

    public static bool IsPage(HttpRequest request) =>
        !ApiPrefixes.Any(prefix => request.Path.StartsWithSegments(prefix))
        && (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method));
}
