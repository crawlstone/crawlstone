using System.Security.Claims;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Crawlstone.Engine.Scrape.Files;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Crawlstone.Engine.Scrape.Endpoints;

/// <summary>
/// One page, synchronous.
/// A caller that disconnects cancels it.
/// </summary>
public static class PostScrapeEndpoint
{
    public const string Route = "/api/v1/scrape";

    private const int MaxBodyBytes = 1_000_000;

    [RecordedRequest(RequestKind.Scrape)]
    [RequestSizeLimit(MaxBodyBytes)]
    [Authorize(Policies.Api)]
    [WolverinePost(Route, OperationId = "scrape")]
    public static async Task<ScrapeResult> Post(
        ScrapeRequest? request, ClaimsPrincipal user, IScraper scraper, HttpRequest http,
        CancellationToken cancellationToken)
    {
        // The JSON `null` is a body too
        if (request is null)
            throw new CrawlstoneException(new CrawlstoneError(ErrorCode.InvalidRequest, "The body is empty."));

        var result = await scraper.ScrapeAsync(request, user.Caller, cancellationToken);

        return http.WithFiles(result);
    }
}
