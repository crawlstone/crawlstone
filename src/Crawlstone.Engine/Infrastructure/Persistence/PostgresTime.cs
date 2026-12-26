namespace Crawlstone.Engine.Infrastructure.Persistence;

public static class PostgresTime
{
    extension(DateTimeOffset time)
    {
        /// <summary>
        /// The time cut to microseconds, as exact as Postgres compares.
        /// Store whatever a list is paged by like this, or paging skips or repeats rows.
        /// </summary>
        public DateTimeOffset InMicroseconds() => time.AddTicks(-(time.Ticks % TimeSpan.TicksPerMicrosecond));
    }
}
