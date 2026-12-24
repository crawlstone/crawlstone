using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Crawlstone.Engine.Features.Settings;

public sealed class SettingsHealthCheck(StoredSettings settings) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var result = settings.IsLoaded
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("The settings are not loaded.");

        return Task.FromResult(result);
    }
}
