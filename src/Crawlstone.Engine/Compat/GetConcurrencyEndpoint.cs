using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.Compat.Responses;
using Crawlstone.Engine.Scraping;
using Crawlstone.Engine.Security.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Wolverine.Http;

namespace Crawlstone.Engine.Compat;

public static class GetConcurrencyEndpoint
{
    public const string Route = "/v2/concurrency-check";

    [Authorize(Policies.Api)]
    [WolverineGet(Route)]
    public static CompatConcurrency Get(ScrapesInProgress running, IOptionsMonitor<LimitsOptions> limits) =>
        new(running.Count, limits.CurrentValue.ConcurrentScrapes);
}
