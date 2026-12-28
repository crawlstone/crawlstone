using System.Security.Claims;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Firecrawl.Jobs;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Crawlstone.Engine.Firecrawl.Endpoints;

/// <summary>
/// Firecrawl's start of a batch scrape.
/// Its body is read by <c>CompatJson</c>, as that of a scrape.
/// </summary>
public static class PostCompatBatchEndpoint
{
    public const string Route = CompatJobRoutes.Batches;

    // 10,000 long URLs and the options
    private const int MaxBodyBytes = 10_000_000;

    [RecordedRequest(RequestKind.Batch)]
    [RequestSizeLimit(MaxBodyBytes)]
    [Authorize(Policies.Api)]
    [WolverinePost(Route)]
    public static Task<CompatJobStarted> Post(
        HttpRequest request, ClaimsPrincipal user, ICompatJobStarter jobs, CancellationToken cancellationToken) =>
        jobs.StartBatchAsync(request, user.Caller, cancellationToken);
}
