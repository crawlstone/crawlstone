using Crawlstone.Features.Compat.Responses;
using Crawlstone.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Features.Compat;

public static class GetCreditUsageEndpoint
{
    public const string Route = "/v2/team/credit-usage";

    [Authorize(Policies.Api)]
    [WolverineGet(Route)]
    public static CompatCreditUsage Get() => new();
}
