using Crawlstone.Engine.Infrastructure.Authorization;
using Crawlstone.Engine.Infrastructure.Http;

namespace Crawlstone.Engine.Features.Compat;

/// <summary>Takes every `/v2` request no other endpoint takes.</summary>
internal static class UnsupportedRoutes
{
    public static void MapUnsupportedRoutes(this IEndpointRouteBuilder endpoints) =>
        endpoints
            .MapUnknownRoutes("v2")
            .RequireAuthorization(Policies.Api);
}
