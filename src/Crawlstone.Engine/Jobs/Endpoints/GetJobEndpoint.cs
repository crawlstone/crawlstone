using System.Security.Claims;
using Crawlstone.Engine.ApiKeys.Limits;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Crawlstone.Engine.Jobs.Results;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Engine.Jobs.Endpoints;

public static class GetJobEndpoint
{
    public const string Route = "/api/v1/jobs/{id}";

    [StatusRequest]
    [Authorize(Policies.Api)]
    [WolverineGet(Route, OperationId = "getJob")]
    public static Task<JobSummary> Get(
        Guid id, ClaimsPrincipal user, JobReader jobs, CancellationToken cancellationToken) =>
        jobs.GetAsync(id, user.Caller, cancellationToken);

    public static string UrlOf(Guid id) => $"/api/v1/jobs/{id}";
}
