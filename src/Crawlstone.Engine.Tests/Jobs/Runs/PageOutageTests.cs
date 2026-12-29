using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Infrastructure.Shutdown;
using Crawlstone.Engine.Jobs.Runs;
using Crawlstone.Engine.Tests.Jobs.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

namespace Crawlstone.Engine.Tests.Jobs.Runs;

public class PageOutageTests(JobsFixture fixture, PostgresServer server) : JobsTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Database_That_Is_Away_A_Page_Fails_Only_Once_It_Is_Back()
    {
        // Arrange
        var connectionString = await server.CreateDatabaseAsync(nameof(PageOutageTests));
        await using var database = NpgsqlDataSource.Create(connectionString);
        await AllowConnectionsAsync(connectionString, isAllowed: false);

        // Act
        var handling = HandleAsync(new DatabaseOutage(database, NullLogger<DatabaseOutage>.Instance));
        var during = () => handling.WaitAsync(Timeouts.ShortFetch, TimeProvider.System, Ct);
        var after = () => handling.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);

        // Assert
        await during.Should().ThrowAsync<TimeoutException>();
        await AllowConnectionsAsync(connectionString, isAllowed: true);
        await after.Should().ThrowAsync<IOException>();
    }

    private Task HandleAsync(DatabaseOutage outage) =>
        ScrapeJobPageHandler.HandleAsync(
            message: new ScrapeJobPage(AggregateId, Service<Ids>().New()),
            runner: new FailingRunner(),
            outage: outage,
            shutdown: Service<ShutdownSignal>(),
            ct: Ct);

    // From another database of the server, as this one lets nobody in
    private static async Task AllowConnectionsAsync(string connectionString, bool isAllowed)
    {
        var target = new NpgsqlConnectionStringBuilder(connectionString);
        var name = target.Database;
        target.Database = "postgres";

        await using var server = NpgsqlDataSource.Create(target);
        await using var command = server.CreateCommand($"alter database \"{name}\" allow_connections {isAllowed}");
        await command.ExecuteNonQueryAsync(Ct);
    }

    private sealed class FailingRunner : IPageRunner
    {
        public Task<bool> RunAsync(ScrapeJobPage message, CancellationToken cancellationToken) =>
            throw new IOException("The database is away.");
    }
}
