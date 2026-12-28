using System.Security.Claims;
using Crawlstone.Engine.ApiKeys.Limits;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Engine.ApiKeys.Endpoints;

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
