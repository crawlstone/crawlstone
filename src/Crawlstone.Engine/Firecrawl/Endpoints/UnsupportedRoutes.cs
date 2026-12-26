using Crawlstone.Engine.Common.Http;
using Crawlstone.Engine.Security.Authorization;

namespace Crawlstone.Engine.Firecrawl.Endpoints;

// Takes every `/v2` request no other endpoint takes
internal static class UnsupportedRoutes
{
    public static void MapUnsupportedRoutes(this IEndpointRouteBuilder endpoints) =>
        endpoints
            .MapUnknownRoutes("v2")
            .RequireAuthorization(Policies.Api);
}
