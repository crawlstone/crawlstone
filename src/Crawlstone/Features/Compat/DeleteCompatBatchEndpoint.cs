using System.Security.Claims;
using Crawlstone.Features.Compat.Responses;
using Crawlstone.Features.Jobs;
using Crawlstone.Infrastructure.Authentication;
using Crawlstone.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Features.Compat;

/// <summary>Cancels a batch scrape that runs.</summary>
public static class DeleteCompatBatchEndpoint
{
    [Authorize(Policies.Api)]
    [WolverineDelete(GetCompatBatchEndpoint.Route)]
    public static Task<CompatCancelled> Delete(
        Guid id, ClaimsPrincipal user, ICompatJobs jobs, CancellationToken cancellationToken) =>
        jobs.CancelAsync(JobKind.Batch, id, user.Caller, cancellationToken);
}
