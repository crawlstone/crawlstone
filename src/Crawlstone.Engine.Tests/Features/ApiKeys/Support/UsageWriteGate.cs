using Npgsql;

namespace Crawlstone.Engine.Tests.Features.ApiKeys.Support;

// Holds the lock every write of the usage waits for, so a write stays under way until the gate opens
public sealed class UsageWriteGate : IAsyncDisposable
{
    private const string Key = "hashtextextended('crawlstone_api_key_usage', 0)";

    private readonly NpgsqlConnection _connection;

    private UsageWriteGate(NpgsqlConnection connection) => _connection = connection;

    public static async Task<UsageWriteGate> CloseAsync(NpgsqlDataSource database, CancellationToken ct)
    {
        var gate = new UsageWriteGate(await database.OpenConnectionAsync(ct));
        await gate.ExecuteAsync($"select pg_advisory_lock({Key})", ct);

        return gate;
    }

    public Task OpenAsync(CancellationToken ct) => ExecuteAsync($"select pg_advisory_unlock({Key})", ct);

    // Going back to the pool unlocks too, for a test that failed with the gate closed
    public ValueTask DisposeAsync() => _connection.DisposeAsync();

    private async Task ExecuteAsync(string sql, CancellationToken ct)
    {
        await using var command = new NpgsqlCommand(sql, _connection);
        await command.ExecuteNonQueryAsync(ct);
    }
}
