using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.AspNetCore.Routing.Template;

namespace Flint.Infrastructure.Http;

/// <summary>
/// Takes every request under an API's prefix that no other endpoint takes. Without it the dashboard's own catch-all,
/// a GET, makes an unknown POST a 405.
/// </summary>
public static class UnknownRoutes
{
    private const string CatchAll = "/{**path}";

    extension(IEndpointRouteBuilder endpoints)
    {
        /// <summary>The prefix is one segment, such as `api`.</summary>
        public IEndpointConventionBuilder MapUnknownRoutes(string prefix)
        {
            Func<HttpRequest, EndpointDataSource, StatusCodeHttpResult> answer =
                (request, sources) => Answer(prefix, request, sources);

            return endpoints
                .Map($"/{prefix}{CatchAll}", answer)
                .ExcludeFromDescription();
        }
    }

    // A route that takes the method and still did not match broke a constraint, such as an id that is none
    internal static bool IsOtherMethod(IEnumerable<RouteEndpoint> routes, string prefix, PathString path, string method)
    {
        var matching = routes
            .Where(endpoint => IsUnder(endpoint, prefix) && !IsCatchAll(endpoint, prefix))
            .Where(endpoint => Matches(endpoint, path))
            .ToList();

        return matching.Count > 0 && !matching.Any(endpoint => Takes(endpoint, method));
    }

    // The error handling writes the body
    private static StatusCodeHttpResult Answer(string prefix, HttpRequest request, EndpointDataSource sources)
    {
        var routes = sources.Endpoints.OfType<RouteEndpoint>();
        var isOtherMethod = IsOtherMethod(routes, prefix, request.Path, request.Method);

        return TypedResults.StatusCode(isOtherMethod
            ? StatusCodes.Status405MethodNotAllowed
            : StatusCodes.Status404NotFound);
    }

    private static bool IsCatchAll(RouteEndpoint endpoint, string prefix) =>
        endpoint.RoutePattern.RawText == $"/{prefix}{CatchAll}";

    private static bool IsUnder(RouteEndpoint endpoint, string prefix) =>
        endpoint.RoutePattern.PathSegments is [{ Parts: [RoutePatternLiteralPart first] }, ..]
        && first.Content == prefix;

    private static bool Matches(RouteEndpoint endpoint, PathString path)
    {
        var template = new RouteTemplate(endpoint.RoutePattern);
        return new TemplateMatcher(template, []).TryMatch(path, []);
    }

    private static bool Takes(RouteEndpoint endpoint, string method) =>
        endpoint.Metadata.GetMetadata<IHttpMethodMetadata>() is { } taken && taken.HttpMethods.Contains(method);
}
