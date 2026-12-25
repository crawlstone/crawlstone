using Marten;
using Npgsql;

namespace Crawlstone.Engine.Features.Settings;

/// <summary>The settings in Postgres, and what instances tell each other about them there.</summary>
public sealed class SettingsStorage(IDocumentStore store, StoreOptions options, NpgsqlDataSource database)
{
    private const string Channel = "crawlstone_settings";

    // Not `select pg_notify`: Marten would read its row as the answer to the append in the same batch
    private const string Notify = $"notify {Channel}";

    private const string LockChanges = $"select pg_advisory_xact_lock(hashtextextended('{Channel}', 0))";

    /// <summary>
    /// Creates the table where a first start or a new release needs it. The settings load before Marten's own startup
    /// does that, so this takes the same lock against another instance starting now.
    /// </summary>
    public async Task EnsureCreatedAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using var command = new NpgsqlCommand("select pg_advisory_xact_lock($1)", connection, transaction);
        command.Parameters.Add(new() { Value = (long)options.ApplyChangesLockId });
        await command.ExecuteNonQueryAsync(cancellationToken);

        await store.Storage.Database.EnsureStorageExistsAsync(typeof(SettingOverrides), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<SettingOverrides> LoadAsync(CancellationToken cancellationToken)
    {
        await using var session = store.QuerySession();
        return await LoadAsync(session, cancellationToken);
    }

    /// <summary>
    /// Opens a transaction no other change runs beside, on any instance, so what it reads holds until it saves.
    /// </summary>
    public async Task<IDocumentSession> OpenChangeAsync(string changedBy, CancellationToken cancellationToken)
    {
        var session = store.LightweightSession();

        try
        {
            session.LastModifiedBy = changedBy;
            await session.BeginTransactionAsync(cancellationToken);
            await using var command = new NpgsqlCommand(LockChanges, session.Connection);
            await command.ExecuteNonQueryAsync(cancellationToken);

            return session;
        }
        catch
        {
            await session.DisposeAsync();
            throw;
        }
    }

    public async Task<SettingOverrides> LoadAsync(IQuerySession session, CancellationToken cancellationToken) =>
        await session.LoadAsync<SettingOverrides>(SettingOverrides.StreamId, cancellationToken)
        ?? SettingOverrides.None;

    /// <summary>Saves the events, the overrides and the audit entries, and tells every instance.</summary>
    public async Task SaveAsync(
        IDocumentSession session, IReadOnlyList<object> changes, CancellationToken cancellationToken)
    {
        session.Events.Append(SettingOverrides.StreamId, changes);
        session.QueueSqlCommand(Notify);
        await session.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Calls `changed` once it listens and after every change since, until the connection breaks. After a `heartbeat`
    /// without one it asks the database for a sign of life, since a connection can die without a word, and calls
    /// `changed` then too.
    /// </summary>
    public async Task ListenAsync(
        Func<CancellationToken, Task> changed, TimeSpan heartbeat, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand($"listen {Channel}", connection);
        await command.ExecuteNonQueryAsync(cancellationToken);

        while (true)
        {
            await changed(cancellationToken);

            if (!await connection.WaitAsync(heartbeat, cancellationToken))
                await CheckAsync(connection, cancellationToken);
        }
    }

    // A dead connection fails it, at the latest after the command's timeout
    private static async Task CheckAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("select 1", connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
