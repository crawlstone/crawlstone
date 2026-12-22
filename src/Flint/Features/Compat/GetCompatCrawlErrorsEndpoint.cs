using System.Security.Claims;
using Flint.Features.ApiKeys;
using Flint.Features.Compat.Responses;
using Flint.Features.Jobs;
using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Flint.Features.Compat;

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
