using Flint.Infrastructure.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.AspNetCore.Routing.Template;

namespace Flint.Features.Compat;

/// <summary>
/// Takes every `/v2` request no other endpoint takes. Without it the dashboard's own catch-all, a GET, makes an
/// unknown POST a 405.
/// </summary>
internal static class UnsupportedRoutes
{
    private const string Pattern = "/v2/{**path}";

    extension(IEndpointRouteBuilder endpoints)
    {
        public void MapUnsupportedRoutes() =>
            endpoints
                .Map(Pattern, Answer)
                .RequireAuthorization(Policies.Api);
    }

    // The error handling writes the body
    private static StatusCodeHttpResult Answer(HttpRequest request, EndpointDataSource endpoints)
    {
        var isOtherMethod = endpoints.Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText != Pattern && IsOfFacade(endpoint))
            .Any(endpoint => Matches(endpoint, request.Path) && !Takes(endpoint, request.Method));

        return TypedResults.StatusCode(isOtherMethod
            ? StatusCodes.Status405MethodNotAllowed
            : StatusCodes.Status404NotFound);
    }

    private static bool IsOfFacade(RouteEndpoint endpoint) =>
        endpoint.RoutePattern.PathSegments is [{ Parts: [RoutePatternLiteralPart { Content: "v2" }] }, ..];

    private static bool Matches(RouteEndpoint endpoint, PathString path)
    {
        var template = new RouteTemplate(endpoint.RoutePattern);
        return new TemplateMatcher(template, []).TryMatch(path, []);
    }

    // Then the path broke a constraint of the route, such as an id that is none
    private static bool Takes(RouteEndpoint endpoint, string method) =>
        endpoint.Metadata.GetMetadata<IHttpMethodMetadata>() is { } taken && taken.HttpMethods.Contains(method);
}
