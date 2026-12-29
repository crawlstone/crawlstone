using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Activity.Summary;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Activity.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Crawlstone.Engine.Tests.Activity.Summary;

public class KeyUsageReaderTests(ActivityFixture fixture) : ActivityTestBase(fixture)
{
    private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(200);

    private IDocumentStore Store => Host.Services.GetRequiredService<IDocumentStore>();

    [Fact]
    public async Task Given_A_Count_That_Hangs_A_Key_Counted_Before_Still_Has_Its_Answer()
    {
        // Arrange
        var reader = NewReader(Timeouts.Fetch, Timeouts.Fetch);
        var known = NewId();
        await StoreRequestAsync(known);
        await reader.ListMonthsAsync(known, Ct);
        await StoreRequestAsync(known);

        // Act
        var hold = await HoldLogAsync();
        var hanging = reader.ListMonthsAsync(NewId(), Ct);
        var months = await reader.ListMonthsAsync(known, Ct);
        var hung = !hanging.IsCompleted;

        await hold.DisposeAsync();
        await hanging;

        // Assert
        hung.Should().BeTrue();
        months.Should().ContainSingle();
        months[0].Requests.Should().Be(1);
    }

    [Fact]
    public async Task Given_A_Count_That_Runs_Another_Key_Waits_Only_So_Long()
    {
        // Arrange
        var reader = NewReader(waitLimit: Short, countLimit: Timeouts.Fetch);
        var hold = await HoldLogAsync();

        // Act
        var running = reader.ListMonthsAsync(NewId(), Ct);
        var refused = await Record.ExceptionAsync(() => reader.ListMonthsAsync(NewId(), Ct));
        await hold.DisposeAsync();
        var months = await running;

        // Assert
        months.Should().BeEmpty();
        CodeOf(refused).Should().Be(ErrorCode.Unavailable);
    }

    [Fact]
    public async Task Given_A_Count_That_Takes_Too_Long_It_Is_Refused_And_Not_Tried_Again_At_Once()
    {
        // Arrange
        var reader = NewReader(waitLimit: Timeouts.Fetch, countLimit: Short);
        var key = NewId();
        var hold = await HoldLogAsync();

        // Act
        var first = await Record.ExceptionAsync(() => reader.ListMonthsAsync(key, Ct));
        await hold.DisposeAsync();
        var second = await Record.ExceptionAsync(() => reader.ListMonthsAsync(key, Ct));

        // Assert
        CodeOf(first).Should().Be(ErrorCode.Unavailable);
        CodeOf(second).Should().Be(ErrorCode.Unavailable);
    }

    private static ErrorCode? CodeOf(Exception? exception) => (exception as CrawlstoneException)?.Error.Code;

    private Guid NewId() => Host.Services.GetRequiredService<Ids>().New();

    private KeyUsageReader NewReader(TimeSpan waitLimit, TimeSpan countLimit) =>
        new(Store, Host.Services.GetRequiredService<TimeProvider>(), new NetworkClock(TimeProvider.System))
        {
            WaitLimit = waitLimit,
            CountLimit = countLimit
        };

    private async Task StoreRequestAsync(Guid keyId)
    {
        await using var session = Store.LightweightSession();
        session.Store(RequestRecords.WithId(NewId()) with { KeyId = keyId });
        await session.SaveChangesAsync(Ct);
    }

    // Nobody reads the log until the connection is closed
    private async Task<NpgsqlConnection> HoldLogAsync()
    {
        await Store.Storage.Database.EnsureStorageExistsAsync(typeof(RequestRecord), Ct);
        var connection = Store.Storage.Database.CreateConnection();
        await connection.OpenAsync(Ct);
        await using var command = connection.CreateCommand();
        command.CommandText =
            $"begin; lock table {Store.Options.DatabaseSchemaName}.mt_doc_requestrecord in access exclusive mode";
        await command.ExecuteNonQueryAsync(Ct);

        return connection;
    }
}
