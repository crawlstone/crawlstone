using System.Security.Claims;
using Flint.Features.Compat.Responses;
using Flint.Features.Jobs;
using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Flint.Features.Compat;

/// <summary>Cancels a batch scrape that runs.</summary>
public static class DeleteCompatBatchEndpoint
{
    [Authorize(Policies.Api)]
    [WolverineDelete(GetCompatBatchEndpoint.Route)]
    public static Task<CompatCancelled> Delete(
        Guid id, ClaimsPrincipal user, ICompatJobs jobs, CancellationToken cancellationToken) =>
        jobs.CancelAsync(JobKind.Batch, id, user.Caller, cancellationToken);
}
