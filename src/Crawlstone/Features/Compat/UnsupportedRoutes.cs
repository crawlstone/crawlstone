using Crawlstone.Infrastructure.Http;
using Crawlstone.Infrastructure.Authorization;

namespace Crawlstone.Features.Compat;

/// <summary>Takes every `/v2` request no other endpoint takes.</summary>
internal static class UnsupportedRoutes
{
    extension(IEndpointRouteBuilder endpoints)
    {
        public void MapUnsupportedRoutes() =>
            endpoints
                .MapUnknownRoutes("v2")
                .RequireAuthorization(Policies.Api);
    }
}
