using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Engine.Infrastructure.Security.Authorization;

namespace Crawlstone.Engine.Firecrawl.Endpoints;

// Takes every `/v2` request no other endpoint takes
internal static class UnsupportedRoutes
{
    public static void MapUnsupportedRoutes(this IEndpointRouteBuilder endpoints) =>
        endpoints
            .MapUnknownRoutes("v2")
            .RequireAuthorization(Policies.Api);
}
