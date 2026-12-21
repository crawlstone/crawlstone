using Marten;
using Npgsql;

namespace Flint.Features.ApiKeys;

/// <summary>Writes the use of keys every few seconds and once more as the host stops, after the last request.</summary>
public sealed class ApiKeyUsageWriter(
    ApiKeyUsageLog log, IDocumentStore store, TimeProvider time, ILogger<ApiKeyUsageWriter> logger)
    : BackgroundService
{
    // How late the dashboard sees a use, and how much of it a crash loses
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);

    // Two instances adding to one count, during a deploy for example, would lose one of the two
    private const string LockUsages = "select pg_advisory_xact_lock(hashtextextended('flint_api_key_usage', 0))";

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        await TryWriteAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, time);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            // Not the stopping token: a write cut off as it commits would be counted once more
            await TryWriteAsync(CancellationToken.None);
        }
    }

    private async Task TryWriteAsync(CancellationToken cancellationToken)
    {
        var usages = log.Take();
        if (usages.Count == 0) return;

        try
        {
            await WriteAsync(usages, cancellationToken);
        }
        catch (Exception exception)
        {
            log.Add(usages);
            logger.LogWarning(exception, "The use of API keys can't be written and is kept for the next time");
        }
    }

    private async Task WriteAsync(IReadOnlyCollection<ApiKeyUsage> usages, CancellationToken cancellationToken)
    {
        await using var session = store.LightweightSession();
        await session.BeginTransactionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(LockUsages, session.Connection);
        await command.ExecuteNonQueryAsync(cancellationToken);

        var ids = usages.Select(usage => usage.Id);
        var stored = await session.LoadManyAsync<ApiKeyUsage>(cancellationToken, ids);
        var storedOf = stored.ToDictionary(usage => usage.Id);
        var sums = usages.Select(usage => storedOf.TryGetValue(usage.Id, out var known) ? known.Plus(usage) : usage);

        session.StoreObjects(sums);
        await session.SaveChangesAsync(cancellationToken);
    }
}
