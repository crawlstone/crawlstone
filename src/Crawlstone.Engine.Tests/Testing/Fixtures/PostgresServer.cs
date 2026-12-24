using Npgsql;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(Crawlstone.Engine.Tests.Testing.Fixtures.PostgresServer))]

namespace Crawlstone.Engine.Tests.Testing.Fixtures;

// One container for the whole run, a database per fixture
public sealed class PostgresServer : IAsyncLifetime
{
    // The production image (docker-compose.yml)
    private const string Image = "postgres:18";

    private readonly SemaphoreSlim _creating = new(1, 1);

    // Durability is pointless for a throwaway server, and every host keeps its own connection pool
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(Image)
        .WithDatabase("crawlstone")
        .WithUsername("crawlstone")
        .WithPassword("crawlstone")
        .WithCommand(
            "-c", "max_connections=1000",
            "-c", "fsync=off",
            "-c", "synchronous_commit=off",
            "-c", "full_page_writes=off")
        .Build();

    // A name needs only be unique on a server that lives for one run, so a count names it without the clock
    private int _databases;

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    // CREATE DATABASE copies template1 under a lock, so fixtures starting together create theirs one at a time
    public async Task<string> CreateDatabaseAsync(string prefix)
    {
        var number = Interlocked.Increment(ref _databases);
        var name = $"{prefix[..Math.Min(prefix.Length, 24)]}_{number}".ToLowerInvariant();

        await _creating.WaitAsync();
        try
        {
            await ExecuteAsync($"CREATE DATABASE \"{name}\"");
        }
        finally
        {
            _creating.Release();
        }

        var database = new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
        {
            Database = name,
            IncludeErrorDetail = true
        };

        return database.ConnectionString;
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_container.GetConnectionString());
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    public async ValueTask DisposeAsync()
    {
        _creating.Dispose();
        await _container.DisposeAsync();
    }
}
