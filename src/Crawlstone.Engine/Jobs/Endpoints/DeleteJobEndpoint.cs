using System.Security.Claims;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Crawlstone.Engine.Jobs.Results;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Engine.Jobs.Endpoints;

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
