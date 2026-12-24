using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Tests.Features.ApiKeys.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

namespace Crawlstone.Engine.Tests.Features.ApiKeys;

// A writer of its own on the host's database, so that a test decides when it stops
public class ApiKeyUsageWriterTests(ApiKeysFixture fixture) : ApiKeysTestBase(fixture)
{
    private ApiKeyUsageLog Log => field ??= new ApiKeyUsageLog(Fixture.Clock);

    private NpgsqlDataSource Database => Host.Services.GetRequiredService<NpgsqlDataSource>();

    // As a host does whose owner stops it while it stops by itself: the first to return may take the services away
    [Fact]
    public async Task Given_Two_Stops_At_Once_The_Second_Waits_For_The_Write_Of_The_First()
    {
        // Arrange
        await using var gate = await UsageWriteGate.CloseAsync(Database, Ct);
        using var writer = NewWriter(Host.Services.GetRequiredService<IDocumentStore>());
        Log.Record(AggregateId);

        // Act
        var first = writer.StopAsync(Ct);
        var second = writer.StopAsync(Ct);
        var returnedEarly = second.IsCompleted;

        await gate.OpenAsync(Ct);
        await second;
        var usage = await LoadAsync<ApiKeyUsage>(AggregateId);

        // Assert
        returnedEarly.Should().BeFalse();
        usage!.Requests.Should().Be(1);

        await first;
    }

    [Fact]
    public async Task Given_A_Host_Without_Time_Left_The_Uses_Are_Written()
    {
        // Arrange
        using var writer = NewWriter(Host.Services.GetRequiredService<IDocumentStore>());
        Log.Record(AggregateId);

        // Act
        await writer.StopAsync(new CancellationToken(canceled: true));
        var usage = await LoadAsync<ApiKeyUsage>(AggregateId);

        // Assert
        usage!.Requests.Should().Be(1);
    }

    [Fact]
    public async Task Given_A_Write_That_Fails_After_Saving_Its_Uses_Count_Once()
    {
        // Arrange
        await using var store = NewStore(new FailsOnceAfterSaving());
        using var writer = NewWriter(store);
        Log.Record(AggregateId);

        // Act
        await writer.StopAsync(Ct);
        await writer.StopAsync(Ct);
        var usage = await LoadAsync<ApiKeyUsage>(AggregateId);

        // Assert
        usage!.Requests.Should().Be(1);
    }

    private ApiKeyUsageWriter NewWriter(IDocumentStore store) =>
        new(Log, store, Fixture.Clock, NullLogger<ApiKeyUsageWriter>.Instance);

    private DocumentStore NewStore(IDocumentSessionListener listener) =>
        DocumentStore.For(options =>
        {
            options.Connection(Database);
            options.Listeners.Add(listener);
        });
}
