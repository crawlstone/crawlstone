using System.Security.Claims;
using Flint.Features.Activity;
using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Authorization;
using Flint.Infrastructure.Errors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Flint.Features.Scraping;

/// <summary>One page, synchronous. A caller that disconnects cancels it.</summary>
public static class PostScrapeEndpoint
{
    public const string Route = "/api/v1/scrape";

    private const int MaxBodyBytes = 1_000_000;

    [RecordedRequest(RequestKind.Scrape)]
    [RequestSizeLimit(MaxBodyBytes)]
    [Authorize(Policies.Api)]
    [WolverinePost(Route, OperationId = "scrape")]
    public static Task<ScrapeResult> Post(
        ScrapeRequest? request, ClaimsPrincipal user, IScraper scraper, CancellationToken cancellationToken)
    {
        // The JSON `null` is a body too
        if (request is null) throw new FlintException(new FlintError(ErrorCode.InvalidRequest, "The body is empty."));

        return scraper.ScrapeAsync(request, user.Caller, cancellationToken);
    }
}
