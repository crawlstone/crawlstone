using System.Security.Claims;
using Flint.Features.ApiKeys;
using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Flint.Features.Jobs;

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
