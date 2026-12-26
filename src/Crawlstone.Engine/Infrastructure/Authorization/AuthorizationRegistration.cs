using Crawlstone.Engine.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace Crawlstone.Engine.Infrastructure.Authorization;

public static class AuthorizationRegistration
{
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
