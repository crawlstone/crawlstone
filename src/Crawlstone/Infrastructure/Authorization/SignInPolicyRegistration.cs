using System.Security.Claims;
using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Engine.Infrastructure.Authorization;
using Crawlstone.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Crawlstone.Infrastructure.Authorization;

public static class SignInPolicyRegistration
{
    // After every Configure, so the key alone stays the default of no host that has a sign-in
    public static IServiceCollection AddSignInPolicies(this IServiceCollection services)
    {
        services
            .AddOptions<AuthorizationOptions>()
            .PostConfigure<IOptionsMonitor<AuthentikOptions>>(ConfigurePolicies);

        return services;
    }

    private static void ConfigurePolicies(AuthorizationOptions options, IOptionsMonitor<AuthentikOptions> authentik)
    {
        var dashboard = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireAssertion(context => IsMember(context.User))
            .Build();

        // Closed by default: the path decided whether a key or a session is read, so either will do
        var either = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireAssertion(context => context.User.Key is not null || IsMember(context.User))
            .Build();

        options.AddPolicy(SignInPolicies.Dashboard, dashboard);
        options.DefaultPolicy = either;
        options.FallbackPolicy = either;

        // Asked anew each time, since the dashboard can change the group
        bool IsMember(ClaimsPrincipal user) =>
            user.HasClaim(IdentityClaims.Groups, authentik.CurrentValue.RequiredGroup);
    }
}
