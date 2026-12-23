using System.Security.Claims;
using Crawlstone.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Crawlstone.Infrastructure.Authorization;

public static class AuthorizationRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddCrawlstoneAuthorization()
        {
            services.AddAuthorization();
            services
                .AddOptions<AuthorizationOptions>()
                .Configure<IOptions<AuthentikOptions>>(ConfigurePolicies);

            return services;
        }
    }

    private static void ConfigurePolicies(AuthorizationOptions options, IOptions<AuthentikOptions> authentik)
    {
        var requiredGroup = authentik.Value.RequiredGroup;

        var api = new AuthorizationPolicyBuilder(AuthenticationSchemes.ApiKey)
            .RequireAuthenticatedUser()
            .Build();

        var dashboard = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireClaim(IdentityClaims.Groups, requiredGroup)
            .Build();

        // Closed by default: the path decided whether a key or a session is read, so either will do
        var either = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireAssertion(context => IsKeyOrMember(context.User, requiredGroup))
            .Build();

        options.AddPolicy(Policies.Api, api);
        options.AddPolicy(Policies.Dashboard, dashboard);
        options.DefaultPolicy = either;
        options.FallbackPolicy = either;
    }

    private static bool IsKeyOrMember(ClaimsPrincipal user, string requiredGroup) =>
        user.Key is not null || user.HasClaim(IdentityClaims.Groups, requiredGroup);
}
