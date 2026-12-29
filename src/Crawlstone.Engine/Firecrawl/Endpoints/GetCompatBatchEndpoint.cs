using System.Security.Claims;
using Crawlstone.Engine.ApiKeys.Limits;
using Crawlstone.Engine.Firecrawl.Jobs;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Crawlstone.Engine.Jobs.ValueObjects;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Engine.Firecrawl.Endpoints;

/// <summary>
/// How a batch scrape is doing, with its documents, a part at a time.
/// </summary>
public static class GetCompatBatchEndpoint
{
    public const string Route = $"{CompatJobRoutes.Batches}/{{id:guid}}";

    [StatusRequest]
    [WatchedJob(JobKind.Batch)]
    [Authorize(Policies.Api)]
    [WolverineGet(Route)]
    public static Task<CompatJobStatus> Get(
        Guid id, HttpRequest request, ClaimsPrincipal user, ICompatJobs jobs, CancellationToken cancellationToken) =>
        jobs.GetAsync(JobKind.Batch, id, request, user.Caller, cancellationToken);
}
