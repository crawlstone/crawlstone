using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Crawlstone.Engine.Infrastructure.Health;

public static class HealthConfiguration
{
    private const string Readiness = "ready";

    // A Postgres that hangs is as unready as one that refuses
    private static readonly TimeSpan PostgresTimeout = TimeSpan.FromSeconds(5);

    public static IServiceCollection AddCrawlstoneHealth(this IServiceCollection services)
    {
        // Of the settings there is nothing to check: the host answers no request before it has loaded them
        services
            .AddHealthChecks()
            .AddCheck<PostgresHealthCheck>("postgres", tags: [Readiness], timeout: PostgresTimeout);

        return services;
    }

    // Anonymous for the orchestrator's probes
    public static WebApplication MapCrawlstoneHealth(this WebApplication app)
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

    private static HealthCheckOptions Checks(Func<HealthCheckRegistration, bool> predicate) =>
        new()
        {
            Predicate = predicate
        };
}
