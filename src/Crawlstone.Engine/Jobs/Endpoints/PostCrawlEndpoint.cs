using System.Security.Claims;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Crawlstone.Engine.Jobs.Endpoints;

/// <summary>
/// Starts a crawl.
/// The same <c>X-Idempotency-Key</c> gets the same job for a day.
/// </summary>
public static class PostCrawlEndpoint
{
    public const string Route = "/api/v1/crawls";

    private const int MaxBodyBytes = 1_000_000;

    [RecordedRequest(RequestKind.Crawl)]
    [RequestSizeLimit(MaxBodyBytes)]
    [Authorize(Policies.Api)]
    [WolverinePost(Route, OperationId = "startCrawl")]
    public static async Task<Accepted<JobReference>> Post(
        CrawlRequest? request, ClaimsPrincipal user, JobStarter jobs,
        [FromHeader(Name = PostBatchEndpoint.KeyHeader)] string? key, CancellationToken cancellationToken)
    {
        // The JSON `null` is a body too
        if (request is null)
            throw new CrawlstoneException(new CrawlstoneError(ErrorCode.InvalidRequest, "The body is empty."));

        var job = await jobs.StartCrawlAsync(request, user.Caller, JobStartKey.FromHeader(key), cancellationToken);

        return TypedResults.Accepted(GetJobEndpoint.UrlOf(job.Id), job);
    }
}
