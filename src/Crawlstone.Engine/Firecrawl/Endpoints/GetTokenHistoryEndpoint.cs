using System.Security.Claims;
using Crawlstone.Engine.Activity;
using Crawlstone.Engine.Firecrawl.Account;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Engine.Firecrawl.Endpoints;

/// <summary>
/// The tokens of the calling key by month; <c>byApiKey</c> adds its name.
/// </summary>
public static class GetTokenHistoryEndpoint
{
    public const string Route = "/v2/team/token-usage/historical";

    [Authorize(Policies.Api)]
    [WolverineGet(Route)]
    public static async Task<CompatUsageHistory<CompatTokenPeriod>> Get(
        bool? byApiKey, ClaimsPrincipal user, IKeyUsageReader usage, CancellationToken cancellationToken)
    {
        var caller = user.Caller;
        var name = byApiKey is true
            ? caller.Name
            : null;
        var months = await usage.ListMonthsAsync(caller.KeyId!.Value, cancellationToken);
        var periods = months.Select(month => new CompatTokenPeriod(month, name));

        return new CompatUsageHistory<CompatTokenPeriod>([.. periods]);
    }
}
