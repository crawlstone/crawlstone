using Marten;
using Npgsql;
using SessionOptions = Marten.Services.SessionOptions;

namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>
/// Writes the use of keys every few seconds and once more as the host stops, after the last request.
/// </summary>
public sealed class ApiKeyUsageWriter(
    ApiKeyUsageLog log, IDocumentStore store, TimeProvider time, ILogger<ApiKeyUsageWriter> logger)
    : BackgroundService
{
    /// <summary>
    /// How often the use of keys is written: how late the dashboard sees it and how much a crash loses.
    /// </summary>
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);

    // Ends before the container is killed, 15 s after a grace period that ran out
    private static readonly TimeSpan LastWriteLimit = TimeSpan.FromSeconds(10);

    // Two instances adding to one count, during a deploy for example, would lose one of the two
    private const string LockUsages = "select pg_advisory_xact_lock(hashtextextended('crawlstone_api_key_usage', 0))";

    private readonly SemaphoreSlim _writing = new(1, 1);

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);

        // Not the host's token: others may have used its time up, and what is not written now is lost
        using var limit = new CancellationTokenSource(LastWriteLimit, time);
        await TryWriteAsync(limit.Token);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, time);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            // Not the stopping token: the stop waits for this write, so it may end
            await TryWriteAsync(CancellationToken.None);
        }
    }

    private async Task TryWriteAsync(CancellationToken cancellationToken)
    {
        try
        {
            await WriteInTurnAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "The use of API keys can't be written and is kept for the next time");
        }
    }

    // A host can be stopped twice at once, and the first stop to return takes the database away from the other
    private async Task WriteInTurnAsync(CancellationToken cancellationToken)
    {
        await _writing.WaitAsync(cancellationToken);
        var usages = log.Take();

        try
        {
            if (usages.Count > 0) await WriteAsync(usages, cancellationToken);
        }
        catch
        {
            log.Add(usages);
            throw;
        }
        finally
        {
            _writing.Release();
        }
    }

    private async Task WriteAsync(IReadOnlyCollection<ApiKeyUsage> usages, CancellationToken cancellationToken)
    {
        await using var connection = store.Storage.Database.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(LockUsages, connection, transaction);
        await command.ExecuteNonQueryAsync(cancellationToken);

        await using var session = store.LightweightSession(SessionOptions.ForTransaction(transaction));
        var stored = await session.LoadManyAsync<ApiKeyUsage>(cancellationToken, usages.Select(usage => usage.Id));
        session.StoreObjects(SumsOf(stored, usages));
        await session.SaveChangesAsync(cancellationToken);

        // Last and not to be cut off: whatever failed after it would count the uses once more
        await transaction.CommitAsync(CancellationToken.None);
    }

    private static IEnumerable<ApiKeyUsage> SumsOf(
        IReadOnlyList<ApiKeyUsage> stored, IReadOnlyCollection<ApiKeyUsage> usages)
    {
        var storedOf = stored.ToDictionary(usage => usage.Id);

        return usages.Select(usage => storedOf.TryGetValue(usage.Id, out var known) ? known.Plus(usage) : usage);
    }
}
