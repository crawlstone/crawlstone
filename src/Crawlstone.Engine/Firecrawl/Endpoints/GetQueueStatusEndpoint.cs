using System.Security.Claims;
using Crawlstone.Engine.ApiKeys.Limits;
using Crawlstone.Engine.Firecrawl.Account;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Crawlstone.Engine.Jobs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Wolverine.Http;

namespace Crawlstone.Engine.Firecrawl.Endpoints;

/// <summary>
/// The open pages of the calling key's jobs, which is what Firecrawl calls a job here.
/// </summary>
public static class GetQueueStatusEndpoint
{
    public const string Route = "/v2/team/queue-status";

    [Authorize(Policies.Api)]
    [WolverineGet(Route)]
    public static async Task<CompatQueueStatus> Get(
        ClaimsPrincipal user, OpenJobs jobs, IOptionsMonitor<LimitsOptions> limits,
        CancellationToken cancellationToken)
    {
        var open = await jobs.ListAsync(user.Caller, cancellationToken);
        var active = open.Sum(job => job.Active);
        var waiting = open.Sum(job => job.Waiting);

        return new CompatQueueStatus(
            JobsInQueue: active + waiting,
            ActiveJobsInQueue: active,
            WaitingJobsInQueue: waiting,
            MaxConcurrency: limits.CurrentValue.ConcurrentScrapes
        );
    }
}
