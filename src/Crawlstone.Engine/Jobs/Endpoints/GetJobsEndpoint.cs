using System.Security.Claims;
using Crawlstone.Engine.ApiKeys.Limits;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Crawlstone.Engine.Jobs.Endpoints;

/// <summary>
/// The jobs the calling key can read, the newest first.
/// </summary>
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
