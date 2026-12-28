using System.Security.Claims;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Firecrawl.Scrape;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Crawlstone.Engine.Firecrawl.Endpoints;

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
