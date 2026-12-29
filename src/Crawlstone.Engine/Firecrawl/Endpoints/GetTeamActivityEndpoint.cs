using System.Security.Claims;
using Crawlstone.Engine.ApiKeys.Limits;
using Crawlstone.Engine.Firecrawl.Account;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Crawlstone.Engine.Firecrawl.Endpoints;

/// <summary>
/// What the calling key asked for in the last 24 hours, a part at a time.
/// </summary>
public static class GetTeamActivityEndpoint
{
    public const string Route = "/v2/team/activity";

    [StatusRequest]
    [Authorize(Policies.Api)]
    [WolverineGet(Route)]
    public static Task<CompatActivities> Get(
        [FromQuery] CompatActivityFilter filter, ClaimsPrincipal user, ICompatActivityReader activity,
        CancellationToken cancellationToken) =>
        activity.ListAsync(filter, user.Caller, cancellationToken);
}
