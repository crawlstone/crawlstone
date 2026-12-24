namespace Crawlstone.Engine.Infrastructure.Retention;

internal static class ExpiredRows
{
    /// <summary>
    /// The statement that deletes the rows a query finds, by their id. The query locks them first: a row that was
    /// renewed in between stays, one that another sweep deletes is passed over. Materialized, or Postgres may run the
    /// query, and its limit, more than once.
    /// </summary>
    public static string Delete(string table, string query) =>
        $"""
         with expired as materialized ({query} for update skip locked)
         delete from {table} as gone using expired where gone.id = expired.id
         """;
}
