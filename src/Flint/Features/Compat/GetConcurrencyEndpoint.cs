using Flint.Features.ApiKeys;
using Flint.Features.Compat.Responses;
using Flint.Features.Scraping;
using Flint.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Wolverine.Http;

namespace Flint.Features.Compat;

public static class GetConcurrencyEndpoint
{
    public const string Route = "/v2/concurrency-check";

    [Authorize(Policies.Api)]
    [WolverineGet(Route)]
    public static CompatConcurrency Get(ScrapesInProgress running, IOptionsMonitor<LimitsOptions> limits) =>
        new(running.Count, limits.CurrentValue.ConcurrentScrapes);
}
