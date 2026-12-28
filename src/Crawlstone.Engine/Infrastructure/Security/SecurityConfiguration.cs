using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Authorization;
using Crawlstone.Engine.Infrastructure.Security.DataProtection;
using Microsoft.AspNetCore.Authorization;

namespace Crawlstone.Engine.Infrastructure.Security;

public static class SecurityConfiguration
{
    /// <summary>
    /// Adds the key ring and who may call what.
    /// </summary>
    public static IServiceCollection AddCrawlstoneSecurity(
        this IServiceCollection services, IConfiguration configuration) =>
        services
            .AddCrawlstoneDataProtection(configuration)
            .AddCrawlstoneAuthorization();

    // A PostConfigure wins over these whichever of the two is registered first
    /// <summary>
    /// Closes every endpoint to whoever has no key.
    /// A host with a sign-in sets its own default and fallback policy in a <c>PostConfigure</c>.
    /// </summary>
    public static IServiceCollection AddCrawlstoneAuthorization(this IServiceCollection services) =>
        services.AddAuthorization(ConfigurePolicies);

    private static void ConfigurePolicies(AuthorizationOptions options)
    {
        var api = new AuthorizationPolicyBuilder(AuthenticationSchemes.ApiKey)
            .RequireAuthenticatedUser()
            .Build();

        options.AddPolicy(Policies.Api, api);
        options.DefaultPolicy = api;
        options.FallbackPolicy = api;
    }
}
