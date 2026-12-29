using Npgsql;

namespace Crawlstone.Engine.Infrastructure.Critterstack.Persistence;

/// <summary>
/// Tells when the database answers again, for work whose retries an outage would use up.
/// </summary>
public sealed partial class DatabaseOutage(NpgsqlDataSource database, ILogger<DatabaseOutage> logger)
{
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Returns once the database answers, which is at once unless it is away.
    /// </summary>
    public async Task WaitForEndAsync(CancellationToken cancellationToken)
    {
        for (var isFirst = true; !await AnswersAsync(cancellationToken); isFirst = false)
        {
            if (isFirst) LogWaiting();
            await Task.Delay(Pause, TimeProvider.System, cancellationToken);
        }
    }

    // A connection of the pool can be one that broke since, so opening it proves nothing
    private async Task<bool> AnswersAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var command = database.CreateCommand("select 1");
            await command.ExecuteScalarAsync(cancellationToken);

            return true;
        }
        catch (NpgsqlException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }

    [LoggerMessage(LogLevel.Warning, "A page of a job waits until the database answers again")]
    private partial void LogWaiting();
}
