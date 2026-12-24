using System.Security.Claims;
using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Engine.Infrastructure.Authorization;
using Crawlstone.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Crawlstone.Infrastructure.Authorization;

public static class SignInPolicyRegistration
{
    extension(IServiceCollection services)
    {
        // After every Configure, so the key alone stays the default of no host that has a sign-in
        public IServiceCollection AddSignInPolicies()
        {
            services
                .AddOptions<AuthorizationOptions>()
                .PostConfigure<IOptions<AuthentikOptions>>(ConfigurePolicies);

            return services;
        }
    }

    private static void ConfigurePolicies(AuthorizationOptions options, IOptions<AuthentikOptions> authentik)
    {
        var requiredGroup = authentik.Value.RequiredGroup;

        var dashboard = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireClaim(IdentityClaims.Groups, requiredGroup)
            .Build();

        // Closed by default: the path decided whether a key or a session is read, so either will do
        var either = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireAssertion(context => IsKeyOrMember(context.User, requiredGroup))
            .Build();

        options.AddPolicy(SignInPolicies.Dashboard, dashboard);
        options.DefaultPolicy = either;
        options.FallbackPolicy = either;
    }

    private static bool IsKeyOrMember(ClaimsPrincipal user, string requiredGroup) =>
        user.Key is not null || user.HasClaim(IdentityClaims.Groups, requiredGroup);
}
