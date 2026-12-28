using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Activity.Queries;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Tests.Activity.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Crawlstone.Engine.Tests.Activity.Log;

public class RequestIndexesTests(ActivityFixture fixture) : ActivityTestBase(fixture)
{
    // Enough that reading them all costs the planner more than any index
    private const int Records = 1_000;

    public static TheoryData<string, RequestFilter> FiltersWithoutAMatch { get; } = new()
    {
        { "host_start", new RequestFilter { Host = "nowhere.example" } },
        { "key_idat", new RequestFilter { KeyId = Guid.Empty } },
        { "key_idat", new RequestFilter { KeyIds = [Guid.Empty, Guid.AllBitsSet] } },
        { "kindat", new RequestFilter { Kind = RequestKind.Batch } },
        { "outcomeat", new RequestFilter { Outcome = RequestOutcome.Cancelled } },
        { "error_codeat", new RequestFilter { ErrorCode = "nothing" } },
        { "target_start", new RequestFilter { Search = "https://nowhere.example/" } },
        { "target_start", new RequestFilter { Search = "nowhere" } }
    };

    [Theory]
    [MemberData(nameof(FiltersWithoutAMatch))]
    public async Task Given_A_Filter_Without_A_Match_Its_Own_Index_Says_So(string index, RequestFilter filter)
    {
        // Arrange
        await StoreManyAsync();

        // Act
        var plan = await ExplainAsync(filter with { Window = TimeSpan.FromDays(30) });

        // Assert
        plan.Should().Contain($"mt_doc_requestrecord_idx_{index}");
        plan.Should().NotContain("Seq Scan");
    }

    // A definition Postgres writes back in other words would build its index anew on every start
    [Fact]
    public async Task Given_A_Database_That_Is_Up_To_Date_The_Next_Start_Changes_Nothing()
    {
        // Act
        var migrate = () => Host.DocumentStore().Storage.Database.AssertDatabaseMatchesConfigurationAsync(Ct);

        // Assert
        await migrate.Should().NotThrowAsync();
    }

    // Days old, so no other test's newest requests or last day holds them
    private async Task StoreManyAsync()
    {
        var ids = Host.Services.GetRequiredService<Ids>();
        var start = Fixture.Clock.GetUtcNow().AddDays(-5);
        var records = Enumerable
            .Range(0, Records)
            .Select(number => RequestRecords.WithId(ids.New()) with
            {
                At = start.AddSeconds(-number),
                Host = $"host-{number}.example",
                Target = $"https://host-{number}.example/"
            })
            .ToList();

        await Host.DocumentStore().BulkInsertAsync(records, cancellation: Ct);
        await ReadAsync(new NpgsqlCommand("analyze mt_doc_requestrecord"));
    }

    private async Task<string> ExplainAsync(RequestFilter filter)
    {
        await using var session = Host.DocumentStore().QuerySession();
        var command = session
            .Query<RequestRecord>()
            .Matching(filter, Fixture.Clock.GetUtcNow())
            .OrderByDescending(record => record.At)
            .Take(50)
            .ToCommand();

        command.CommandText = $"explain {command.CommandText}";

        return await ReadAsync(command);
    }

    private async Task<string> ReadAsync(NpgsqlCommand command)
    {
        await using var connection = Host.DocumentStore().Storage.Database.CreateConnection();
        await connection.OpenAsync(Ct);
        command.Connection = connection;
        await using var reader = await command.ExecuteReaderAsync(Ct);
        List<string> lines = [];

        while (await reader.ReadAsync(Ct))
        {
            lines.Add(reader.GetString(0));
        }

        return string.Join('\n', lines);
    }
}
