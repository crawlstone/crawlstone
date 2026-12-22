using System.Security.Claims;
using Flint.Features.Activity;
using Flint.Features.Compat.Responses;
using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Flint.Features.Compat;

/// <summary>Firecrawl's `map`. Its body is read by `CompatJson`, since clients send more than Flint knows.</summary>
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
