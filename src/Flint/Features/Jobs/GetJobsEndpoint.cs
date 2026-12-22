using System.Security.Claims;
using Flint.Features.ApiKeys;
using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Flint.Features.Jobs;

/// <summary>The jobs of the calling key, the newest first.</summary>
public static class GetJobsEndpoint
{
    public const string Route = "/api/v1/jobs";

    [StatusRequest]
    [Authorize(Policies.Api)]
    [WolverineGet(Route, OperationId = "listJobs")]
    public static Task<ItemPage<JobSummary>> Get(
        [FromQuery] JobFilter filter, ClaimsPrincipal user, JobReader jobs, CancellationToken cancellationToken) =>
        jobs.ListAsync(filter, user.Caller, cancellationToken);
}
