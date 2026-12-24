using Crawlstone.Engine.Features.Activity;
using Crawlstone.Engine.Infrastructure.Live;
using Crawlstone.Engine.Infrastructure.Persistence;
using Crawlstone.Engine.Tests.Features.Activity.Support;
using Crawlstone.Engine.Tests.Infrastructure.Live.Support;
using Marten;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

namespace Crawlstone.Engine.Tests.Features.Activity;

public class RequestLogWriterTests(ActivityFixture fixture) : ActivityTestBase(fixture)
{
    private readonly RequestQueue _queue = new();

    private readonly WarningRecorder<RequestLogWriter> _logger = new();

    [Fact]
    public async Task Given_A_Record_The_Database_Refuses_The_Others_Are_Written()
    {
        // Arrange
        var good = RequestRecords.WithId(AggregateId);
        var bad = RequestRecords.WithId(Guid.CreateVersion7(Fixture.Clock.GetUtcNow())) with { CallerName = "a\0b" };
        using var writer = WriterOn(Host.DocumentStore());
        _queue.Add(bad);
        _queue.Add(good);

        // Act
        await writer.StopAsync(Ct);
        await writer.StoppedAsync(Ct);

        // Assert
        _queue.Count.Should().Be(0);
        (await Host.FindRecordAsync(bad.Id, Ct)).Should().BeNull();
        (await Host.FindRecordAsync(good.Id, Ct)).Should().BeEquivalentTo(good);
    }

    // An index entry holds about 2,700 bytes, and text that doesn't compress fills them
    [Fact]
    public async Task Given_An_Address_Longer_Than_An_Index_Entry_It_Is_Written()
    {
        // Arrange
        var record = RequestRecords.WithId(AggregateId) with
        {
            Target = $"https://shop.example/{Requests.LongPath}"
        };

        using var writer = WriterOn(Host.DocumentStore());
        _queue.Add(record);

        // Act
        await writer.StopAsync(Ct);
        await writer.StoppedAsync(Ct);

        // Assert
        (await Host.FindRecordAsync(record.Id, Ct)).Should().BeEquivalentTo(record);
    }

    [Fact]
    public async Task Given_A_Database_That_Was_Away_Its_Records_Are_Written_As_The_Host_Stops()
    {
        // Arrange
        var name = $"away_{AggregateId:N}";
        await using var store = DocumentStore.For(ConnectionStringOf(name));
        using var writer = WriterOn(store);
        _queue.Add(RequestRecords.WithId(AggregateId));

        // Act
        await writer.StartAsync(Ct);
        await _logger.Warned.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);
        await CreateDatabaseAsync(name);
        await writer.StopAsync(Ct);
        await writer.StoppedAsync(Ct);

        // Assert
        await using var session = store.QuerySession();
        (await session.LoadAsync<RequestRecord>(AggregateId, Ct)).Should().NotBeNull();
    }

    [Fact]
    public async Task Given_Work_That_Ends_While_Other_Services_Stop_Its_Record_Is_Written()
    {
        // Arrange
        using var writer = WriterOn(Host.DocumentStore());

        // Act
        await writer.StartAsync(Ct);
        await writer.StopAsync(Ct);
        _queue.Add(RequestRecords.WithId(AggregateId));
        await writer.StoppedAsync(Ct);

        // Assert
        (await Host.FindRecordAsync(AggregateId, Ct)).Should().NotBeNull();
    }

    private RequestLogWriter WriterOn(IDocumentStore store) =>
        new(
            queue: _queue,
            store: store,
            live: new LiveFeed(NullLogger<LiveFeed>.Instance),
            time: Fixture.Clock,
            logger: _logger
        );

    private string ConnectionStringOf(string database)
    {
        var connectionString = Host.Services
            .GetRequiredService<IConfiguration>()
            .GetConnectionString(PersistenceRegistration.ConnectionStringName);

        var other = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Database = database
        };

        return other.ConnectionString;
    }

    private async Task CreateDatabaseAsync(string name)
    {
        await using var command = Host.Services
            .GetRequiredService<NpgsqlDataSource>()
            .CreateCommand($"create database {name}");

        await command.ExecuteNonQueryAsync(Ct);
    }
}
