using System.Security.Claims;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Firecrawl.Map;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Crawlstone.Engine.Firecrawl.Endpoints;

/// <summary>
/// Firecrawl's <c>map</c>.
/// Its body is read by <c>CompatJson</c>, since clients send more than Crawlstone knows.
/// </summary>
public static class PostCompatMapEndpoint
{
    public const string Route = "/v2/map";

    private const int MaxBodyBytes = 100_000;

    [RecordedRequest(RequestKind.Map)]
    [RequestSizeLimit(MaxBodyBytes)]
    [Authorize(Policies.Api)]
    [WolverinePost(Route)]
    public static Task<CompatMapResponse> Post(
        HttpRequest request, ClaimsPrincipal user, ICompatSiteMapper mapper, CancellationToken cancellationToken) =>
        mapper.MapAsync(request, user.Caller, cancellationToken);
}
