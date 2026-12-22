using System.Security.Claims;
using Flint.Features.ApiKeys;
using Flint.Features.Compat.Responses;
using Flint.Features.Jobs;
using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Flint.Features.Compat;

/// <summary>The pages of a batch scrape that could not be fetched.</summary>
public static class GetCompatBatchErrorsEndpoint
{
    public const string Route = $"{GetCompatBatchEndpoint.Route}/errors";

    [StatusRequest]
    [Authorize(Policies.Api)]
    [WolverineGet(Route)]
    public static Task<CompatJobErrors> Get(
        Guid id, ClaimsPrincipal user, ICompatJobs jobs, CancellationToken cancellationToken) =>
        jobs.ListErrorsAsync(JobKind.Batch, id, user.Caller, cancellationToken);
}
