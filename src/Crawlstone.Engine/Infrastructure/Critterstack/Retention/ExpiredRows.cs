namespace Crawlstone.Engine.Infrastructure.Critterstack.Retention;

internal static class ExpiredRows
{
    // Locks first: a renewed or locked row stays. Materialized, or Postgres may run the query and its limit twice
    public static string Delete(string table, string query) =>
        $"""
         with expired as materialized ({query} for update skip locked)
         delete from {table} as gone using expired where gone.id = expired.id
         """;
}
