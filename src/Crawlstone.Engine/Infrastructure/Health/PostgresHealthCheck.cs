using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace Crawlstone.Engine.Infrastructure.Health;

/// <summary>
/// Reports ready only while Postgres answers.
/// </summary>
public sealed class PostgresHealthCheck(NpgsqlDataSource database) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await using var command = database.CreateCommand("select 1");
        await command.ExecuteScalarAsync(cancellationToken);

        return HealthCheckResult.Healthy();
    }
}
