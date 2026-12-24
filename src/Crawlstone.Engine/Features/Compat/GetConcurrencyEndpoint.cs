using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Features.Compat.Responses;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Wolverine.Http;

namespace Crawlstone.Engine.Features.Compat;

public static class GetConcurrencyEndpoint
{
    public const string Route = "/v2/concurrency-check";

    [Authorize(Policies.Api)]
    [WolverineGet(Route)]
    public static CompatConcurrency Get(ScrapesInProgress running, IOptionsMonitor<LimitsOptions> limits) =>
        new(running.Count, limits.CurrentValue.ConcurrentScrapes);
}
