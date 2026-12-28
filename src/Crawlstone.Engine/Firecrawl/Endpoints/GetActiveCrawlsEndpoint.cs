using System.Security.Claims;
using Crawlstone.Engine.ApiKeys.Limits;
using Crawlstone.Engine.Firecrawl.Jobs;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Jobs.ValueObjects;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Engine.Firecrawl.Endpoints;

/// <summary>
/// The crawls of the calling key that run.
/// </summary>
public static class GetActiveCrawlsEndpoint
{
    public const string Route = $"{CompatJobRoutes.Crawls}/active";

    [StatusRequest]
    [Authorize(Policies.Api)]
    [WolverineGet(Route)]
    public static async Task<CompatActiveCrawls> Get(
        ClaimsPrincipal user, OpenJobs jobs, CancellationToken cancellationToken)
    {
        var caller = user.Caller;
        var open = await jobs.ListAsync(caller, cancellationToken);
        var crawls = open
            .Where(job => job.Kind is JobKind.Crawl)
            .Select(job => new CompatActiveCrawl(
                Id: job.Id,
                TeamId: caller.KeyId,
                Url: job.Url?.OriginalString,
                Options: CompatCrawlOptions.Of(job)));

        return new CompatActiveCrawls([.. crawls]);
    }
}
