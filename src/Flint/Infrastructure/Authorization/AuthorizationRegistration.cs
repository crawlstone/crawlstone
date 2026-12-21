using Flint.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Flint.Infrastructure.Authorization;

public static class AuthorizationRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddFlintAuthorization()
        {
            services.AddAuthorization();
            services
                .AddOptions<AuthorizationOptions>()
                .Configure<IOptions<AuthentikOptions>>(ConfigurePolicies);

            return services;
        }
    }

    // Closed by default: an endpoint without a policy of its own needs the dashboard's too
    private static void ConfigurePolicies(AuthorizationOptions options, IOptions<AuthentikOptions> authentik)
    {
        var dashboard = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireClaim(IdentityClaims.Groups, authentik.Value.RequiredGroup)
            .Build();

        options.AddPolicy(Policies.Dashboard, dashboard);
        options.DefaultPolicy = dashboard;
        options.FallbackPolicy = dashboard;
    }
}
