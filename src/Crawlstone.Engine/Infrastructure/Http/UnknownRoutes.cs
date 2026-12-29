using Crawlstone.Engine.Infrastructure.Errors;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.AspNetCore.Routing.Template;
using Microsoft.Net.Http.Headers;

namespace Crawlstone.Engine.Infrastructure.Http;

// Without it the dashboard's own catch-all, a GET, makes an unknown POST a 405
/// <summary>
/// Takes every request under an API's prefix that no other endpoint takes.
/// </summary>
public static class UnknownRoutes
{
    private const string CatchAll = "/{**path}";

    /// <summary>
    /// Maps the catch-all of one API.
    /// </summary>
    /// <param name="endpoints">Where to map it.</param>
    /// <param name="prefix">The first path segment of the API, such as <c>api</c>.</param>
    /// <param name="noSuchId">
    /// The sentence for a route that is there when what stands in the place of an id is none; <c>null</c> for the same
    /// answer as on any other route.
    /// </param>
    /// <returns>The builder of the mapped endpoint.</returns>
    public static IEndpointConventionBuilder MapUnknownRoutes(
        this IEndpointRouteBuilder endpoints, string prefix, string? noSuchId = null)
    {
        Func<HttpContext, EndpointDataSource, StatusCodeHttpResult> answer =
            (context, sources) => Answer(prefix, noSuchId, context, sources);

        return endpoints
            .Map($"/{prefix}{CatchAll}", answer)
            .ExcludeFromDescription();
    }

    // A route that takes the method and still did not match broke a constraint, such as an id that is none
    internal static bool IsOtherMethod(IEnumerable<RouteEndpoint> routes, string prefix, PathString path, string method)
    {
        var matching = MatchingRoutes(routes, prefix, path);

        return matching.Count > 0 && !matching.Any(endpoint => Takes(endpoint, method));
    }

    // Each once and sorted, so the `Allow` of a path is always the same
    internal static IReadOnlyList<string> MethodsOf(
        IEnumerable<RouteEndpoint> routes, string prefix, PathString path) =>
    [
        .. MatchingRoutes(routes, prefix, path)
            .SelectMany(endpoint => endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? [])
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
    ];

    // The route is there and takes the method, but it was passed over for what the body is said to be
    private static bool IsOtherContentType(IEnumerable<RouteEndpoint> routes, string prefix, HttpRequest request)
    {
        var taking = MatchingRoutes(routes, prefix, request.Path)
            .Where(endpoint => Takes(endpoint, request.Method))
            .ToList();

        return taking.Count > 0 && !taking.Any(endpoint => Reads(endpoint, request.ContentType));
    }

    private static bool IsWithoutId(IEnumerable<RouteEndpoint> routes, string prefix, HttpRequest request) =>
        routes
            .Where(endpoint => IsUnder(endpoint, prefix) && !IsCatchAll(endpoint, prefix))
            .Where(endpoint => Takes(endpoint, request.Method))
            .Any(endpoint => ValuesOf(endpoint, request.Path) is not null && !Matches(endpoint, request.Path));

    // The error handling writes the body
    private static StatusCodeHttpResult Answer(
        string prefix, string? noSuchId, HttpContext context, EndpointDataSource sources)
    {
        var routes = sources.Endpoints.OfType<RouteEndpoint>();
        var request = context.Request;

        if (IsOtherMethod(routes, prefix, request.Path, request.Method))
        {
            context.Response.Headers.Allow = string.Join(", ", MethodsOf(routes, prefix, request.Path));
            return TypedResults.StatusCode(StatusCodes.Status405MethodNotAllowed);
        }

        if (noSuchId is not null && IsWithoutId(routes, prefix, request))
            throw new CrawlstoneException(new CrawlstoneError(ErrorCode.NotFound, noSuchId));

        return TypedResults.StatusCode(IsOtherContentType(routes, prefix, request)
            ? StatusCodes.Status415UnsupportedMediaType
            : StatusCodes.Status404NotFound);
    }

    private static List<RouteEndpoint> MatchingRoutes(
        IEnumerable<RouteEndpoint> routes, string prefix, PathString path) =>
    [
        .. routes
            .Where(endpoint => IsUnder(endpoint, prefix) && !IsCatchAll(endpoint, prefix))
            .Where(endpoint => Matches(endpoint, path))
    ];

    // A route that names no content type reads whatever is sent
    private static bool Reads(RouteEndpoint endpoint, string? contentType)
    {
        if (endpoint.Metadata.GetMetadata<IAcceptsMetadata>() is not { ContentTypes.Count: > 0 } accepts) return true;

        return MediaTypeHeaderValue.TryParse(contentType, out var sent)
            && accepts.ContentTypes.Any(accepted => sent.IsSubsetOf(MediaTypeHeaderValue.Parse(accepted)));
    }

    private static bool IsCatchAll(RouteEndpoint endpoint, string prefix) =>
        endpoint.RoutePattern.RawText == $"/{prefix}{CatchAll}";

    private static bool IsUnder(RouteEndpoint endpoint, string prefix) =>
        endpoint.RoutePattern.PathSegments is [{ Parts: [RoutePatternLiteralPart first] }, ..]
        && first.Content == prefix;

    private static bool Matches(RouteEndpoint endpoint, PathString path) =>
        ValuesOf(endpoint, path) is { } values
        && endpoint.RoutePattern.Parameters.Where(IsGuid).All(id => Guid.TryParse($"{values[id.Name]}", out _));

    // The parameters in the path whatever they hold, or null when the route is another
    private static RouteValueDictionary? ValuesOf(RouteEndpoint endpoint, PathString path)
    {
        var values = new RouteValueDictionary();
        var template = new RouteTemplate(endpoint.RoutePattern);

        return new TemplateMatcher(template, []).TryMatch(path, values)
            ? values
            : null;
    }

    // The one constraint a route of Crawlstone has: a word in the place of an id is another route
    private static bool IsGuid(RoutePatternParameterPart parameter) =>
        parameter.ParameterPolicies.Any(policy => policy.Content == "guid");

    private static bool Takes(RouteEndpoint endpoint, string method) =>
        endpoint.Metadata.GetMetadata<IHttpMethodMetadata>() is { } taken && taken.HttpMethods.Contains(method);
}
