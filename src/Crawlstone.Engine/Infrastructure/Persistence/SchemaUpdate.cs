using JasperFx;
using Marten;
using Npgsql;
using Weasel.Core;

namespace Crawlstone.Engine.Infrastructure.Persistence;

/// <summary>
/// Brings the schema up to date before Marten looks at it at start, on a connection without a time limit. The indexes
/// an upgrade adds to millions of rows take minutes, and one that is cut off begins anew with each restart.
/// </summary>
public sealed partial class SchemaUpdate(
    IDocumentStore store, IConfiguration configuration, ILogger<SchemaUpdate> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var options = (StoreOptions)store.Options;
        await using var connection = new NpgsqlConnection(UnlimitedConnectionString());
        await connection.OpenAsync(cancellationToken);

        LogChecking();

        // Marten's own lock, which goes with the connection: another instance waits here until this one is through
        await using var command = new NpgsqlCommand("select pg_advisory_lock(@id)", connection);
        command.Parameters.AddWithValue("id", (long)options.ApplyChangesLockId);
        await command.ExecuteNonQueryAsync(cancellationToken);

        var database = store.Storage.Database;
        var migration = await database.CreateMigrationAsync(cancellationToken);
        if (migration.Difference is SchemaPatchDifference.None) return;

        LogUpdating();
        await database.Migrator.ApplyAllAsync(
            connection, migration, AutoCreate.CreateOrUpdate, options, cancellationToken);
        LogUpdated();
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    // Without the pool, so that closing it gives the lock back
    private string UnlimitedConnectionString() =>
        new NpgsqlConnectionStringBuilder(
            configuration.GetConnectionString(PersistenceRegistration.ConnectionStringName))
        {
            CommandTimeout = 0,
            Pooling = false
        }.ConnectionString;

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Checking the database, once no other instance brings it up to date")]
    private partial void LogChecking();

    [LoggerMessage(Level = LogLevel.Information, Message = "Bringing the database up to date, which can take minutes")]
    private partial void LogUpdating();

    [LoggerMessage(Level = LogLevel.Information, Message = "The database is up to date")]
    private partial void LogUpdated();
}
