using System.Security.Claims;
using Flint.Features.Activity;
using Flint.Features.Compat.Responses;
using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Flint.Features.Compat;

/// <summary>Firecrawl's `scrape`. Its body is read by `CompatJson`, since clients send more than Flint knows.</summary>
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
