using System.Security.Claims;
using Crawlstone.Features.ApiKeys;
using Crawlstone.Features.Compat.Responses;
using Crawlstone.Features.Jobs;
using Crawlstone.Infrastructure.Authentication;
using Crawlstone.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Features.Compat;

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
