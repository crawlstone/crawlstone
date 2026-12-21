using System.Collections.Concurrent;
using System.Diagnostics;
using Flint.Features.ApiKeys;
using Flint.Tests.Features.ApiKeys.Support;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Flint.Tests.Features.ApiKeys;

public class ApiKeySecrecyTests(ApiKeysFixture fixture) : ApiKeysTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Key_Issued_Used_Rotated_And_Refused_No_Log_Line_Holds_It()
    {
        // Act
        var secrets = await UseAsync();

        // Assert
        Logs.Text.Should().Contain("Issued the API key");
        Logs.Text.Should().NotContainAny(secrets);
    }

    [Fact]
    public async Task Given_A_Key_Issued_Used_Rotated_And_Refused_No_Span_Holds_It()
    {
        // Arrange
        var spans = new ConcurrentQueue<System.Diagnostics.Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = _ => true,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = spans.Enqueue
        };
        ActivitySource.AddActivityListener(listener);

        // Act
        var secrets = await UseAsync();

        // Assert
        var text = string.Join('\n', spans.SelectMany(TextsOf));
        text.Should().Contain(CallerEndpoints.Api);
        text.Should().NotContainAny(secrets);
    }

    [Fact]
    public async Task Given_A_Key_Issued_Used_Rotated_And_Refused_No_Table_Holds_It()
    {
        // Act
        var secrets = await UseAsync();

        // Assert
        var rows = await RowsWithAsync(secrets);
        rows.Should().BeEmpty();
    }

    private async Task<string[]> UseAsync()
    {
        var issued = await IssueAsync();
        await StatusOfAsync(issued.Secret);
        var rotated = await Keys.RotateAsync(issued.Id, TimeSpan.Zero, Member, Ct);
        await StatusOfAsync(issued.Secret);
        await StatusOfAsync(rotated.Secret);

        return [issued.Secret.Reveal(), rotated.Secret.Reveal()];
    }

    private static IEnumerable<string> TextsOf(System.Diagnostics.Activity span) =>
    [
        span.DisplayName,
        .. span.TagObjects.Select(tag => $"{tag.Key}={tag.Value}"),
        .. span.Events.SelectMany(@event => @event.Tags).Select(tag => $"{tag.Key}={tag.Value}")
    ];

    // Every table of the database, whichever library made it
    private async Task<IReadOnlyList<string>> RowsWithAsync(string[] secrets)
    {
        const string tables =
            """
            select format('%I.%I', table_schema, table_name) from information_schema.tables
            where table_type = 'BASE TABLE' and table_schema not in ('pg_catalog', 'information_schema')
            """;

        var database = Host.Services.GetRequiredService<NpgsqlDataSource>();
        var found = new List<string>();
        foreach (var table in await ReadAsync(database, tables))
        {
            var rows = await ReadAsync(database, $"select t::text from {table} t");
            found.AddRange(rows.Where(row => secrets.Any(row.Contains)));
        }

        return found;
    }

    private static async Task<IReadOnlyList<string>> ReadAsync(NpgsqlDataSource database, string sql)
    {
        await using var command = database.CreateCommand(sql);
        await using var reader = await command.ExecuteReaderAsync(Ct);

        var rows = new List<string>();
        while (await reader.ReadAsync(Ct))
        {
            rows.Add(reader.GetString(0));
        }

        return rows;
    }
}
