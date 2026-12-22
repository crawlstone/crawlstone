using Flint.Infrastructure.Hosting;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Flint.Infrastructure.Health;

// So a proxy in front sends the next request to another instance, while this one ends its work
public sealed class StoppingHealthCheck(ShutdownSignal shutdown) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var result = shutdown.Stopping.IsCancellationRequested
            ? HealthCheckResult.Unhealthy("Flint is stopping")
            : HealthCheckResult.Healthy();

        return Task.FromResult(result);
    }
}
