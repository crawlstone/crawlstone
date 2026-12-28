using Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;
using Npgsql;

namespace Crawlstone.Engine.Tests.Proxies.Support;

// The rows of every table of a database, whichever library made it
public static class DatabaseText
{
    private const string Tables =
        """
        select format('%I.%I', table_schema, table_name) from information_schema.tables
        where table_type = 'BASE TABLE' and table_schema not in ('pg_catalog', 'information_schema')
        """;

    public static async Task<IReadOnlyList<string>> WithAsync(
        NpgsqlDataSource database, string[] texts, CancellationToken ct)
    {
        var forms = texts
            .SelectMany(SecretForms.Of)
            .ToList();

        var found = new List<string>();
        foreach (var table in await ReadAsync(database, Tables, ct))
        {
            var rows = await ReadAsync(database, $"select t::text from {table} t", ct);
            found.AddRange(rows.Where(row => forms.Any(row.Contains)));
        }

        return found;
    }

    private static async Task<IReadOnlyList<string>> ReadAsync(
        NpgsqlDataSource database, string sql, CancellationToken ct)
    {
        await using var command = database.CreateCommand(sql);
        await using var reader = await command.ExecuteReaderAsync(ct);

        var rows = new List<string>();
        while (await reader.ReadAsync(ct))
        {
            rows.Add(reader.GetString(0));
        }

        return rows;
    }
}
