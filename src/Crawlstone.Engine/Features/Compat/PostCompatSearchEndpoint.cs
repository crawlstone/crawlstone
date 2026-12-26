using System.Security.Claims;
using Crawlstone.Engine.Features.Activity;
using Crawlstone.Engine.Features.Compat.Responses;
using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Engine.Infrastructure.Authorization;
using Crawlstone.Engine.Infrastructure.Callers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Crawlstone.Engine.Features.Compat;

/// <summary>
/// Firecrawl's <c>search</c>.
/// Its body is read by <c>CompatJson</c>, since clients send more than Crawlstone knows.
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
