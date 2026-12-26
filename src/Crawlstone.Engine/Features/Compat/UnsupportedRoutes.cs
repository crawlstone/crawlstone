using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Engine.Security.Authorization;

namespace Crawlstone.Engine.Features.Compat;

// Takes every `/v2` request no other endpoint takes
internal static class UnsupportedRoutes
{
    public static void MapUnsupportedRoutes(this IEndpointRouteBuilder endpoints) =>
        endpoints
            .MapUnknownRoutes("v2")
            .RequireAuthorization(Policies.Api);
}
