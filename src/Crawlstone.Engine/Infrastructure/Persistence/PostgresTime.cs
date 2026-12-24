namespace Crawlstone.Engine.Infrastructure.Persistence;

public static class PostgresTime
{
    extension(DateTimeOffset time)
    {
        /// <summary>
        /// As exact as Postgres compares. Whatever a list is paged by is stored like this: .NET counts ten times finer,
        /// so paging by the rest would skip or repeat a row.
        /// </summary>
        public DateTimeOffset InMicroseconds() => time.AddTicks(-(time.Ticks % TimeSpan.TicksPerMicrosecond));
    }
}
