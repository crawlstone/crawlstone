using System.Security.Claims;
using Crawlstone.Engine.Activity;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Activity.Queries;
using Crawlstone.Engine.ApiKeys.Limits;
using Crawlstone.Engine.Firecrawl.Account;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Crawlstone.Engine.Infrastructure.Security.Callers;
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

    // A key that only fails would have its whole log read at each poll
    private static readonly TimeSpan Window = TimeSpan.FromHours(24);

    // The start of a job has succeeded before any of its pages has
    private static readonly RequestKind[] Kinds =
        [.. Enum.GetValues<RequestKind>().Except([RequestKind.Crawl, RequestKind.Batch])];

    [Authorize(Policies.Api)]
    [WolverineGet(Route)]
    public static async Task<CompatQueueStatus> Get(
        ClaimsPrincipal user, OpenJobs jobs, IRequestLogReader log, IOptionsMonitor<LimitsOptions> limits,
        CancellationToken cancellationToken)
    {
        var open = await jobs.ListAsync(user.Caller, cancellationToken);
        var newest = await log.ListAsync(SucceededOf(user.Caller), cursor: null, count: 1, cancellationToken);
        var active = open.Sum(job => job.Active);
        var waiting = open.Sum(job => job.Waiting);

        return new CompatQueueStatus(
            JobsInQueue: active + waiting,
            ActiveJobsInQueue: active,
            WaitingJobsInQueue: waiting,
            MaxConcurrency: limits.CurrentValue.ConcurrentScrapes,
            MostRecentSuccess: newest.Records is [var record] ? record.At : null
        );
    }

    private static RequestFilter SucceededOf(Caller caller) =>
        new()
        {
            KeyId = caller.KeyId,
            Kinds = Kinds,
            Outcome = RequestOutcome.Succeeded,
            Window = Window
        };
}
