using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Crawlstone.Engine.Infrastructure.Health;

public static class HealthRegistration
{
    private const string Readiness = "ready";

    // A Postgres that hangs is as unready as one that refuses
    private static readonly TimeSpan PostgresTimeout = TimeSpan.FromSeconds(5);

    extension(IServiceCollection services)
    {
        public IServiceCollection AddCrawlstoneHealth()
        {
            // Of the settings there is nothing to check: the host answers no request before it has loaded them
            services
                .AddHealthChecks()
                .AddCheck<PostgresHealthCheck>("postgres", tags: [Readiness], timeout: PostgresTimeout);

            return services;
        }
    }

    extension(WebApplication app)
    {
        // Anonymous for the orchestrator's probes
        public WebApplication MapCrawlstoneHealth()
        {
            app.UseMiddleware<StoppingProbe>();

            app
                .MapHealthChecks(HealthRoutes.Live, Checks(_ => false))
                .AllowAnonymous();

            app
                .MapHealthChecks(HealthRoutes.Ready, Checks(check => check.Tags.Contains(Readiness)))
                .AllowAnonymous();

            return app;
        }
    }

    private static HealthCheckOptions Checks(Func<HealthCheckRegistration, bool> predicate) =>
        new()
        {
            Predicate = predicate
        };
}
