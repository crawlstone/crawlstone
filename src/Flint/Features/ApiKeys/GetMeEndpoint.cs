using System.Security.Claims;
using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Flint.Features.ApiKeys;

public static class GetMeEndpoint
{
    public const string Route = "/api/v1/me";

    [Authorize(Policies.Api)]
    [WolverineGet(Route)]
    public static MeResponse Get(ClaimsPrincipal user, RequestLimiter limiter)
    {
        var key = user.Key!;

        return new MeResponse(
            Name: key.Name,
            LastFour: key.LastFour,
            ExpiresAt: key.ExpiresAt,
            Requests: limiter.AllowanceOf(key),
            StatusRequests: limiter.StatusAllowanceOf(key));
    }
}
