using Crawlstone.Engine.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace Crawlstone.Engine.Infrastructure.Authorization;

public static class AuthorizationRegistration
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Closes every endpoint to whoever has no key. A host with a sign-in puts its own default and fallback in a
        /// PostConfigure, which wins whichever of the two is registered first.
        /// </summary>
        public IServiceCollection AddCrawlstoneAuthorization() => services.AddAuthorization(ConfigurePolicies);
    }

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
