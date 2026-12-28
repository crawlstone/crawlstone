using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Routes.Support;

public static class AppRoutes
{
    // One that names no method takes all, and a GET and a POST stand for them
    private static readonly string[] AnyMethod = ["GET", "POST"];

    extension(IAlbaHost host)
    {
        // Every route of the app, one that a later slice adds included
        public IReadOnlyList<AppRoute> Routes =>
        [
            .. host.Services
                .GetRequiredService<EndpointDataSource>()
                .Endpoints
                .OfType<RouteEndpoint>()
                .SelectMany(RoutesOf)
                .Where(route => !route.IsTest)
        ];
    }

    private static IEnumerable<AppRoute> RoutesOf(RouteEndpoint endpoint)
    {
        var methods = endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? AnyMethod;
        var pattern = $"/{endpoint.RoutePattern.RawText?.TrimStart('/')}";

        return methods.Select(method => new AppRoute(pattern, method, endpoint));
    }
}
