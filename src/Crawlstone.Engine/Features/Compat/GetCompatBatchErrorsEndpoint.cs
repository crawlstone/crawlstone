using System.Security.Claims;
using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Features.Compat.Responses;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Engine.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Engine.Features.Compat;

/// <summary>
/// The pages of a batch scrape that could not be fetched.
/// </summary>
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
