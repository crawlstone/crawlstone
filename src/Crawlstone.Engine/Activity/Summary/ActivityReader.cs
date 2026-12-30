using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Activity.Queries;
using Crawlstone.Engine.Activity.Summary;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Proxies;
using Marten;
using Npgsql;

namespace Crawlstone.Engine.Activity.Summary;

// Counted in the database, so a day of 100,000 requests costs a few rows
internal sealed class ActivityReader(
    IDocumentStore store, IRunningJobs jobs, ProxyCatalog proxies, IRequestLogReader log, TimeProvider time)
    : IActivityReader, IKeyActivityReader
{
    private const int HoursShown = 24;

    private const int FailuresShown = 8;

    private const int JobsShown = 10;

    // As many failed searches in a row in this time count as an outage
    private const int SearchesSeen = 3;

    private static readonly TimeSpan SearchWindow = TimeSpan.FromMinutes(15);

    private static readonly TimeSpan CacheFor = TimeSpan.FromSeconds(15);

    // One reference, which another thread sees whole or not at all
    private CachedSummary? _cached;

    public async Task<ActivitySummary> GetSummaryAsync(CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        if (_cached is var (summary, at) && now - at < CacheFor) return summary;

        var fresh = await CountAsync(now, keyIds: null, cancellationToken);
        _cached = new CachedSummary(fresh, now);

        return fresh;
    }

    public Task<ActivitySummary> GetSummaryAsync(
        IReadOnlyCollection<Guid> keyIds, CancellationToken cancellationToken) =>
        CountAsync(time.GetUtcNow(), keyIds, cancellationToken);

    public Task<IReadOnlyList<RunningJob>> ListRunningJobsAsync(CancellationToken cancellationToken) =>
        jobs.ListAsync(JobsShown, cancellationToken);

    public async Task<IReadOnlyList<ActivityNotice>> ListNoticesAsync(CancellationToken cancellationToken)
    {
        List<ActivityNotice> notices = [];
        if (await AreProxiesDownAsync(cancellationToken))
            notices.Add(new ActivityNotice("All proxies are unavailable.", "/proxies", "Open proxies"));

        if (await IsSearchDownAsync(cancellationToken))
            notices.Add(new ActivityNotice("Search is unavailable.", "/playground", "Try a search"));

        return notices;
    }

    private async Task<bool> AreProxiesDownAsync(CancellationToken cancellationToken)
    {
        var states = await proxies.ListAsync(cancellationToken);
        var enabled = states
            .Where(state => state.Proxy.Enabled)
            .ToList();

        return enabled.Count > 0 && !enabled.Any(state => state.IsAvailable);
    }

    // The providers' own rests are theirs; what the last searches got says as much to a reader
    private async Task<bool> IsSearchDownAsync(CancellationToken cancellationToken)
    {
        var filter = new RequestFilter
        {
            Kind = RequestKind.Search,
            Window = SearchWindow
        };

        var recent = await log.ListAsync(filter, cursor: null, SearchesSeen, cancellationToken);
        var unavailable = ErrorCatalog.Of(ErrorCode.SearchUnavailable).Code;

        return recent.Records.Count == SearchesSeen
            && recent.Records.All(record => record.ErrorCode == unavailable);
    }

    private async Task<ActivitySummary> CountAsync(
        DateTimeOffset now, IReadOnlyCollection<Guid>? keyIds, CancellationToken cancellationToken)
    {
        await store.Storage.Database.EnsureStorageExistsAsync(typeof(RequestRecord), cancellationToken);

        // The last 24 hours to the minute, as their links open them: the first hour of the chart is a part, as the last
        var from = now.AddHours(-HoursShown);
        var first = new DateTimeOffset(from.Year, from.Month, from.Day, from.Hour, 0, 0, TimeSpan.Zero);
        var counted = new Counted(from, keyIds);
        await using var session = store.QuerySession();

        var counts = await CountByHourAsync(session, counted, cancellationToken);
        var hours = Enumerable
            .Range(0, HoursShown + 1)
            .Select(index => HourOf(first.AddHours(index), counts))
            .ToList();
        var median = await MedianAsync(session, counted, cancellationToken);
        var failures = await FailuresAsync(session, counted, cancellationToken);

        return new ActivitySummary(hours, median, failures);
    }

    private async Task<Dictionary<(DateTimeOffset, RequestOutcome), int>> CountByHourAsync(
        IQuerySession session, Counted counted, CancellationToken cancellationToken)
    {
        var sql = $"""
            select date_trunc('hour', {Start}, 'UTC'), (data ->> 'Outcome')::int, count(*)::int
            from {Table} where {Matches(counted)} group by 1, 2
            """;

        var counts = new Dictionary<(DateTimeOffset, RequestOutcome), int>();
        await using var command = Command(sql, counted);
        await using var reader = await session.ExecuteReaderAsync(command, cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            var hour = await reader.GetFieldValueAsync<DateTimeOffset>(0, cancellationToken);
            counts[(hour, (RequestOutcome)reader.GetInt32(1))] = reader.GetInt32(2);
        }

        return counts;
    }

    private async Task<TimeSpan?> MedianAsync(
        IQuerySession session, Counted counted, CancellationToken cancellationToken)
    {
        var sql = $"""
            select percentile_cont(0.5) within group (order by (data ->> 'DurationMs')::bigint)
            from {Table} where {Matches(counted)}
            """;

        await using var command = Command(sql, counted);
        await using var reader = await session.ExecuteReaderAsync(command, cancellationToken);
        var found = await reader.ReadAsync(cancellationToken) && !await reader.IsDBNullAsync(0, cancellationToken);

        return found
            ? TimeSpan.FromMilliseconds(reader.GetDouble(0))
            : null;
    }

    private async Task<IReadOnlyList<FailureGroup>> FailuresAsync(
        IQuerySession session, Counted counted, CancellationToken cancellationToken)
    {
        var sql = $"""
            select data ->> 'ErrorCode', data ->> 'Host', count(*)::int
            from {Table} where {Matches(counted)} and (data ->> 'Outcome')::int = {(int)RequestOutcome.Failed}
            group by 1, 2 order by 3 desc, 1, 2 limit {FailuresShown}
            """;

        List<FailureGroup> groups = [];
        await using var command = Command(sql, counted);
        await using var reader = await session.ExecuteReaderAsync(command, cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            var code = await reader.IsDBNullAsync(0, cancellationToken) ? null : reader.GetString(0);
            var host = await reader.IsDBNullAsync(1, cancellationToken) ? null : reader.GetString(1);
            groups.Add(new FailureGroup(code, host, reader.GetInt32(2)));
        }

        return groups;
    }

    private string Table => $"{store.Options.DatabaseSchemaName}.mt_doc_requestrecord";

    // The expression the index on the start is made of
    private string Start => $"{store.Options.DatabaseSchemaName}.mt_immutable_timestamptz(data ->> 'At')";

    private string Matches(Counted counted) =>
        counted.KeyIds is null
            ? $"{Start} >= $1"
            : $"{Start} >= $1 and (data ->> 'KeyId')::uuid = any($2)";

    private static NpgsqlCommand Command(string sql, Counted counted)
    {
        var command = new NpgsqlCommand(sql);
        command.Parameters.Add(new() { Value = counted.From });
        if (counted.KeyIds is { } keyIds) command.Parameters.Add(new() { Value = keyIds.ToArray() });

        return command;
    }

    private static HourCount HourOf(
        DateTimeOffset start, IReadOnlyDictionary<(DateTimeOffset, RequestOutcome), int> counts) =>
        new(
            start,
            counts.GetValueOrDefault((start, RequestOutcome.Succeeded)),
            counts.GetValueOrDefault((start, RequestOutcome.Failed)),
            counts.GetValueOrDefault((start, RequestOutcome.Cancelled)));

    // Without keys the requests of everybody
    private sealed record Counted(DateTimeOffset From, IReadOnlyCollection<Guid>? KeyIds);

    private sealed record CachedSummary(ActivitySummary Summary, DateTimeOffset At);
}
