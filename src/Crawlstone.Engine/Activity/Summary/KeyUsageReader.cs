using System.Collections.Concurrent;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Infrastructure.Errors;
using Marten;
using Npgsql;

namespace Crawlstone.Engine.Activity.Summary;

// Anyone with a key can ask, and a busy key has millions of rows, so one count runs at a time and lasts a while
internal sealed class KeyUsageReader(IDocumentStore store, TimeProvider time, NetworkClock clock) : IKeyUsageReader
{
    private static readonly TimeSpan CacheFor = TimeSpan.FromMinutes(1);

    private readonly SemaphoreSlim _counting = new(1, 1);

    private readonly ConcurrentDictionary<Guid, CachedMonths> _cached = [];

    // How long a caller waits for the counts of others
    public TimeSpan WaitLimit { get; init; } = TimeSpan.FromSeconds(10);

    public TimeSpan CountLimit { get; init; } = TimeSpan.FromSeconds(10);

    public async Task<IReadOnlyList<MonthlyUsage>> ListMonthsAsync(Guid keyId, CancellationToken cancellationToken)
    {
        if (FindCached(keyId) is { } known) return known.Months ?? throw Busy();
        if (!await _counting.WaitAsync(WaitLimit, cancellationToken)) throw Busy();

        try
        {
            // Another request of the key may have counted meanwhile
            var cached = FindCached(keyId) ?? await CountOnceAsync(keyId, cancellationToken);

            return cached.Months ?? throw Busy();
        }
        finally
        {
            _counting.Release();
        }
    }

    private CachedMonths? FindCached(Guid keyId) =>
        _cached.TryGetValue(keyId, out var cached) && !IsOld(cached)
            ? cached
            : null;

    private bool IsOld(CachedMonths cached) => time.GetUtcNow() - cached.At >= CacheFor;

    // A count that took too long is kept as well, or the next request would hold everybody up again
    private async Task<CachedMonths> CountOnceAsync(Guid keyId, CancellationToken cancellationToken)
    {
        ForgetOld();
        var months = await TryCountAsync(keyId, cancellationToken);
        var counted = new CachedMonths(months, time.GetUtcNow());
        _cached[keyId] = counted;

        return counted;
    }

    private void ForgetOld()
    {
        foreach (var (key, cached) in _cached)
        {
            if (IsOld(cached)) _cached.TryRemove(key, out _);
        }
    }

    private async Task<IReadOnlyList<MonthlyUsage>?> TryCountAsync(Guid keyId, CancellationToken cancellationToken)
    {
        using var timer = new CancellationTokenSource(CountLimit, clock.Provider);
        using var count = CancellationTokenSource.CreateLinkedTokenSource(timer.Token, cancellationToken);

        try
        {
            return await CountAsync(keyId, count.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    private async Task<IReadOnlyList<MonthlyUsage>> CountAsync(Guid keyId, CancellationToken cancellationToken)
    {
        await store.Storage.Database.EnsureStorageExistsAsync(typeof(RequestRecord), cancellationToken);

        var schema = store.Options.DatabaseSchemaName;
        var sql = $"""
            select date_trunc('month', {schema}.mt_immutable_timestamptz(data ->> 'At'), 'UTC'),
                count(*) filter (where (data ->> 'Outcome')::int = {(int)RequestOutcome.Succeeded}
                    and (data ->> 'Kind')::int not in ({(int)RequestKind.Crawl}, {(int)RequestKind.Batch})),
                coalesce(sum(
                    (data -> 'Tokens' ->> 'Input')::bigint + (data -> 'Tokens' ->> 'Output')::bigint), 0)::bigint
            from {schema}.mt_doc_requestrecord where (data ->> 'KeyId')::uuid = $1 group by 1 order by 1
            """;

        List<MonthlyUsage> months = [];
        await using var session = store.QuerySession();
        await using var command = new NpgsqlCommand(sql);
        command.Parameters.Add(new() { Value = keyId });
        await using var reader = await session.ExecuteReaderAsync(command, cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            var month = await reader.GetFieldValueAsync<DateTimeOffset>(0, cancellationToken);
            months.Add(new MonthlyUsage(month, reader.GetInt64(1), reader.GetInt64(2)));
        }

        return months;
    }

    private static CrawlstoneException Busy()
    {
        var error = new CrawlstoneError(
            ErrorCode.Unavailable, "The usage can't be counted right now. Try again in a minute.")
        {
            RetryAfter = CacheFor
        };

        return new CrawlstoneException(error);
    }

    // Without months the count took too long
    private sealed record CachedMonths(IReadOnlyList<MonthlyUsage>? Months, DateTimeOffset At);
}
