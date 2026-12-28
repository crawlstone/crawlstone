using System.Security.Claims;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Crawlstone.Engine.Map.Requests;
using Crawlstone.Engine.Map.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Crawlstone.Engine.Map.Endpoints;

/// <summary>
/// Answers with the addresses of a site in the same request.
/// A caller that disconnects cancels the map.
/// </summary>
public static class PostMapEndpoint
{
    public const string Route = "/api/v1/map";

    private const int MaxBodyBytes = 100_000;

    [RecordedRequest(RequestKind.Map)]
    [RequestSizeLimit(MaxBodyBytes)]
    [Authorize(Policies.Api)]
    [WolverinePost(Route, OperationId = "map")]
    public static Task<MapResult> Post(
        MapRequest? request, ClaimsPrincipal user, ISiteMapper mapper, CancellationToken cancellationToken) =>
        request is null
            // The JSON `null` is a body too
            ? throw new CrawlstoneException(new CrawlstoneError(ErrorCode.InvalidRequest, "The body is empty."))
            : mapper.MapAsync(request, user.Caller, cancellationToken);
}
