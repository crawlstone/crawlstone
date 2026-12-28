using System.Security.Claims;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Firecrawl.Search;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Crawlstone.Engine.Firecrawl.Endpoints;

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
