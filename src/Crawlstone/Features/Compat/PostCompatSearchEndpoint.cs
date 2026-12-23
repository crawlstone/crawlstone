using System.Security.Claims;
using Crawlstone.Features.Activity;
using Crawlstone.Features.Compat.Responses;
using Crawlstone.Infrastructure.Authorization;
using Crawlstone.Infrastructure.Authentication;
using Crawlstone.Infrastructure.Callers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Crawlstone.Features.Compat;

/// <summary>
/// Firecrawl's `search`. Its body is read by `CompatJson`, since clients send more than Crawlstone knows.
/// </summary>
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
