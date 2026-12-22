using System.Security.Claims;
using Flint.Features.Compat.Responses;
using Flint.Features.Jobs;
using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Flint.Features.Compat;

/// <summary>Cancels a crawl that runs.</summary>
public static class DeleteCompatCrawlEndpoint
{
    [Authorize(Policies.Api)]
    [WolverineDelete(GetCompatCrawlEndpoint.Route)]
    public static Task<CompatCancelled> Delete(
        Guid id, ClaimsPrincipal user, ICompatJobs jobs, CancellationToken cancellationToken) =>
        jobs.CancelAsync(JobKind.Crawl, id, user.Caller, cancellationToken);
}
