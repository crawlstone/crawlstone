using Crawlstone.Engine.Firecrawl.Account;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Engine.Firecrawl.Endpoints;

public static class GetCreditUsageEndpoint
{
    public const string Route = "/v2/team/credit-usage";

    [Authorize(Policies.Api)]
    [WolverineGet(Route)]
    public static CompatCreditUsage Get() => new();
}
