using System.Security.Claims;
using Crawlstone.Engine.Features.Compat.Responses;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Engine.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Engine.Features.Compat;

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
