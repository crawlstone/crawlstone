using System.Security.Claims;
using Crawlstone.Features.ApiKeys;
using Crawlstone.Features.Compat.Responses;
using Crawlstone.Features.Jobs;
using Crawlstone.Infrastructure.Authentication;
using Crawlstone.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Features.Compat;

/// <summary>The pages of a crawl that could not be fetched.</summary>
public static class GetCompatCrawlErrorsEndpoint
{
    public const string Route = $"{GetCompatCrawlEndpoint.Route}/errors";

    [StatusRequest]
    [Authorize(Policies.Api)]
    [WolverineGet(Route)]
    public static Task<CompatJobErrors> Get(
        Guid id, ClaimsPrincipal user, ICompatJobs jobs, CancellationToken cancellationToken) =>
        jobs.ListErrorsAsync(JobKind.Crawl, id, user.Caller, cancellationToken);
}
