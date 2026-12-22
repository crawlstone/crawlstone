using System.Security.Claims;
using Flint.Features.Activity;
using Flint.Features.Compat.Responses;
using Flint.Infrastructure.Authorization;
using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Callers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Flint.Features.Compat;

/// <summary>Firecrawl's `search`. Its body is read by `CompatJson`, since clients send more than Flint knows.</summary>
public static class PostCompatSearchEndpoint
{
    public const string Route = "/v2/search";

    private const int MaxBodyBytes = 1_000_000;

    [RecordedRequest(RequestKind.Search)]
    [RequestSizeLimit(MaxBodyBytes)]
    [Authorize(Policies.Api)]
    [WolverinePost(Route)]
    public static Task<CompatSearchResponse> Post(
        HttpRequest request, ClaimsPrincipal user, ICompatSearcher searcher, CancellationToken cancellationToken) =>
        searcher.SearchAsync(request, user.Caller, cancellationToken);
}
