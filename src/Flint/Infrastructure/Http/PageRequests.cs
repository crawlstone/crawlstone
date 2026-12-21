using Microsoft.AspNetCore.Http;

namespace Flint.Infrastructure.Http;

// A browser asking for a page, a GET or HEAD outside the API: the shell answers it, or the provider when signed out
public static class PageRequests
{
    private const string ApiPrefix = "/api";

    public static bool IsPage(HttpRequest request) =>
        !request.Path.StartsWithSegments(ApiPrefix)
        && (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method));
}
