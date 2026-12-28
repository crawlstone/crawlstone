using System.Security.Claims;
using Crawlstone.Engine.Firecrawl.Jobs;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Crawlstone.Engine.Jobs.ValueObjects;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Engine.Firecrawl.Endpoints;

/// <summary>
/// Cancels a batch scrape that runs.
/// </summary>
public static class DeleteCompatBatchEndpoint
{
    [Authorize(Policies.Api)]
    [WolverineDelete(GetCompatBatchEndpoint.Route)]
    public static Task<CompatCancelled> Delete(
        Guid id, ClaimsPrincipal user, ICompatJobs jobs, CancellationToken cancellationToken) =>
        jobs.CancelAsync(JobKind.Batch, id, user.Caller, cancellationToken);
}
