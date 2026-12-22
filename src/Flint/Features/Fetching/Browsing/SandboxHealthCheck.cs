using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Flint.Features.Fetching.Browsing;

// Degraded still counts as ready: pages load, but a hole in Chrome would be one in Flint
internal sealed class SandboxHealthCheck(ChromeStarter starter) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var result = starter.IsRefused
            ? HealthCheckResult.Degraded("Chrome runs without its sandbox")
            : HealthCheckResult.Healthy();

        return Task.FromResult(result);
    }
}
