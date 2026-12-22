using System.Security.Claims;
using Flint.Features.ApiKeys;
using Flint.Features.Compat.Responses;
using Flint.Features.Jobs;
using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Flint.Features.Compat;

/// <summary>How a batch scrape is doing, with its documents, a part at a time.</summary>
public static class GetCompatBatchEndpoint
{
    public const string Route = $"{CompatJobRoutes.Batches}/{{id:guid}}";

    [StatusRequest]
    [Authorize(Policies.Api)]
    [WolverineGet(Route)]
    public static Task<CompatJobStatus> Get(
        Guid id, HttpRequest request, ClaimsPrincipal user, ICompatJobs jobs, CancellationToken cancellationToken) =>
        jobs.GetAsync(JobKind.Batch, id, request, user.Caller, cancellationToken);
}
