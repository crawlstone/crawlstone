using System.Security.Claims;
using Flint.Features.ApiKeys;
using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wolverine.Http;

namespace Flint.Features.Jobs;

/// <summary>The pages of a job in order of discovery, with what was scraped when `include` says `content`.</summary>
public static class GetJobPagesEndpoint
{
    public const string Route = "/api/v1/jobs/{id}/pages";

    [StatusRequest]
    [Authorize(Policies.Api)]
    [WolverineGet(Route, OperationId = "listJobPages")]
    public static Task<ItemPage<JobPageResult>> Get(
        Guid id, [FromQuery] JobPageFilter filter, ClaimsPrincipal user, JobReader jobs,
        CancellationToken cancellationToken) =>
        jobs.ListPagesAsync(id, filter, user.Caller, cancellationToken);
}
