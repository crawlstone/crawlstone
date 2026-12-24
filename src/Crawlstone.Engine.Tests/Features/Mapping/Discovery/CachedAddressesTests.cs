using Crawlstone.Engine.Features.Mapping.Discovery;
using Crawlstone.Engine.Tests.Features.Mapping.Support;
using Marten;
using Npgsql;

namespace Crawlstone.Engine.Tests.Features.Mapping.Discovery;

public class CachedAddressesTests(MappingFixture fixture) : MappingTestBase(fixture)
{
    // A definition Postgres writes back in other words would build its index anew on every start
    [Fact]
    public async Task Given_A_Database_That_Is_Up_To_Date_The_Next_Start_Changes_Nothing()
    {
        // Act
        var migrate = () => Host.DocumentStore().Storage.Database.AssertDatabaseMatchesConfigurationAsync(Ct);

        // Assert
        await migrate.Should().NotThrowAsync();
    }

    [Theory]
    [InlineData("= 'tset.a'")]
    [InlineData("like 'tset.a.%'")]
    public async Task The_Host_Is_Found_By_Its_Index(string condition)
    {
        // Act
        var plan = await ExplainAsync($"select data from mt_doc_cachedpage where {CachedAddresses.Host} {condition}");

        // Assert
        plan.Should().Contain("mt_doc_cachedpage_idx_host");
    }

    // An empty table is read whole unless the planner is told not to
    private async Task<string> ExplainAsync(string query)
    {
        await using var session = NewSession();
        await session.BeginTransactionAsync(Ct);
        await using var setting = new NpgsqlCommand("set local enable_seqscan = off", session.Connection);
        await setting.ExecuteNonQueryAsync(Ct);

        var lines = new List<string>();
        await using var command = new NpgsqlCommand($"explain {query}", session.Connection);
        await using var reader = await command.ExecuteReaderAsync(Ct);

        while (await reader.ReadAsync(Ct))
        {
            lines.Add(reader.GetString(0));
        }

        return string.Join('\n', lines);
    }
}
