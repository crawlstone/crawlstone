using System.Security.Claims;
using Crawlstone.Engine.Firecrawl.Responses;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Security.Authentication;
using Crawlstone.Engine.Security.Authorization;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Engine.Firecrawl;

/// <summary>
/// Cancels a crawl that runs.
/// </summary>
public static class DeleteCompatCrawlEndpoint
{
    [Authorize(Policies.Api)]
    [WolverineDelete(GetCompatCrawlEndpoint.Route)]
    public static Task<CompatCancelled> Delete(
        Guid id, ClaimsPrincipal user, ICompatJobs jobs, CancellationToken cancellationToken) =>
        jobs.CancelAsync(JobKind.Crawl, id, user.Caller, cancellationToken);
}
