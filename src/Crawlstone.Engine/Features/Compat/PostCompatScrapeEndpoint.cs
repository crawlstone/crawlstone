using System.Security.Claims;
using Crawlstone.Engine.Features.Activity;
using Crawlstone.Engine.Features.Compat.Responses;
using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Engine.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Crawlstone.Engine.Features.Compat;

/// <summary>
/// Firecrawl's <c>scrape</c>.
/// Its body is read by <c>CompatJson</c>, since clients send more than Crawlstone knows.
/// </summary>
public static class PostCompatScrapeEndpoint
{
    public const string Route = "/v2/scrape";

    private const int MaxBodyBytes = 1_000_000;

    [RecordedRequest(RequestKind.Scrape)]
    [RequestSizeLimit(MaxBodyBytes)]
    [Authorize(Policies.Api)]
    [WolverinePost(Route)]
    public static Task<CompatScrapeResponse> Post(
        HttpRequest request, ClaimsPrincipal user, ICompatScraper scraper, CancellationToken cancellationToken) =>
        scraper.ScrapeAsync(request, user.Caller, cancellationToken);
}
