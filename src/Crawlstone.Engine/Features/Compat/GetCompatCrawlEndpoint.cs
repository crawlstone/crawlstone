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
/// How a crawl is doing, with its documents, a part at a time.
/// </summary>
public static class GetCompatCrawlEndpoint
{
    public const string Route = $"{CompatJobRoutes.Crawls}/{{id:guid}}";

    [StatusRequest]
    [Authorize(Policies.Api)]
    [WolverineGet(Route)]
    public static Task<CompatJobStatus> Get(
        Guid id, HttpRequest request, ClaimsPrincipal user, ICompatJobs jobs, CancellationToken cancellationToken) =>
        jobs.GetAsync(JobKind.Crawl, id, request, user.Caller, cancellationToken);
}
