using System.Security.Claims;
using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Engine.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Engine.Features.Jobs;

/// <summary>
/// Cancels a job; repeating it changes nothing.
/// </summary>
public static class DeleteJobEndpoint
{
    [Authorize(Policies.Api)]
    [WolverineDelete(GetJobEndpoint.Route, OperationId = "cancelJob")]
    public static Task<JobSummary> Delete(
        Guid id, ClaimsPrincipal user, JobCanceller jobs, CancellationToken cancellationToken) =>
        jobs.CancelAsync(id, user.Caller, cancellationToken);
}
