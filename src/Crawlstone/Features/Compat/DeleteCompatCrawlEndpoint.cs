using System.Security.Claims;
using Crawlstone.Features.Compat.Responses;
using Crawlstone.Features.Jobs;
using Crawlstone.Infrastructure.Authentication;
using Crawlstone.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Features.Compat;

/// <summary>Cancels a crawl that runs.</summary>
public static class DeleteCompatCrawlEndpoint
{
    [Authorize(Policies.Api)]
    [WolverineDelete(GetCompatCrawlEndpoint.Route)]
    public static Task<CompatCancelled> Delete(
        Guid id, ClaimsPrincipal user, ICompatJobs jobs, CancellationToken cancellationToken) =>
        jobs.CancelAsync(JobKind.Crawl, id, user.Caller, cancellationToken);
}
