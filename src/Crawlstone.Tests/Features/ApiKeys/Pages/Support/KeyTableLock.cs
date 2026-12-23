using Marten;
using Npgsql;

namespace Crawlstone.Tests.Features.ApiKeys.Pages.Support;

// Holds every change of a key back while the list can still be read, so a test acts while the change runs
public sealed class KeyTableLock : IAsyncDisposable
{
    private readonly NpgsqlConnection _connection;

    private KeyTableLock(NpgsqlConnection connection) => _connection = connection;

    public static Task<KeyTableLock> TakeAsync(IDocumentStore store, CancellationToken cancellationToken) =>
        TakeAsync(store, "mt_doc_apikey", cancellationToken);

    // Holds a change before it reads the key, so that one that is refused waits too
    public static Task<KeyTableLock> TakeBeforeReadingAsync(
        IDocumentStore store, CancellationToken cancellationToken) =>
        TakeAsync(store, "mt_streams", cancellationToken);

    private static async Task<KeyTableLock> TakeAsync(
        IDocumentStore store, string table, CancellationToken cancellationToken)
    {
        var connection = (NpgsqlConnection)store.Storage.Database.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        // The connection's end lets go of it
        await using var command = new NpgsqlCommand(
            $"begin; lock table public.{table} in exclusive mode", connection);

        await command.ExecuteNonQueryAsync(cancellationToken);
        return new KeyTableLock(connection);
    }

    public async Task ReleaseAsync(CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand("rollback", _connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    // Ends the connection of the change that waits, as when Postgres goes away, again for every retry of Marten's
    public async Task FailAsync(Task change, CancellationToken cancellationToken)
    {
        // A transaction keeps the activity it read first unless told to forget it
        await using var command = new NpgsqlCommand(
            """
            select pg_sleep(0.02);
            select pg_stat_clear_snapshot();
            select pg_terminate_backend(pid)
            from pg_stat_activity
            where datname = current_database() and wait_event_type = 'Lock';
            """,
            _connection);

        while (!change.IsCompleted)
        {
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await change;
    }

    public ValueTask DisposeAsync() => _connection.DisposeAsync();
}
