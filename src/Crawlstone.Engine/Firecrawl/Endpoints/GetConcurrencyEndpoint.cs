using Crawlstone.Engine.ApiKeys.Limits;
using Crawlstone.Engine.Firecrawl.Account;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Crawlstone.Engine.Scrape;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Wolverine.Http;

namespace Crawlstone.Engine.Firecrawl.Endpoints;

public static class GetConcurrencyEndpoint
{
    public const string Route = "/v2/concurrency-check";

    [Authorize(Policies.Api)]
    [WolverineGet(Route)]
    public static CompatConcurrency Get(ScrapesInProgress running, IOptionsMonitor<LimitsOptions> limits) =>
        new(running.Count, limits.CurrentValue.ConcurrentScrapes);
}
