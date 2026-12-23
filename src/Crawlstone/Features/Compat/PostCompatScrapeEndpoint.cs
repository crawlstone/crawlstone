using System.Security.Claims;
using Crawlstone.Features.Activity;
using Crawlstone.Features.Compat.Responses;
using Crawlstone.Infrastructure.Authentication;
using Crawlstone.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Crawlstone.Features.Compat;

/// <summary>
/// Firecrawl's `scrape`. Its body is read by `CompatJson`, since clients send more than Crawlstone knows.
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
