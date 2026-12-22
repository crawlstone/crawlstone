using Flint.Features.ApiKeys;
using Flint.Features.Compat.Responses;
using Flint.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Wolverine.Http;

namespace Flint.Features.Compat;

public static class GetQueueStatusEndpoint
{
    public const string Route = "/v2/team/queue-status";

    // There are no jobs yet, so none waits
    [Authorize(Policies.Api)]
    [WolverineGet(Route)]
    public static CompatQueueStatus Get(IOptionsMonitor<LimitsOptions> limits) =>
        new(
            JobsInQueue: 0,
            ActiveJobsInQueue: 0,
            WaitingJobsInQueue: 0,
            MaxConcurrency: limits.CurrentValue.ConcurrentScrapes
        );
}
