using Crawlstone.Engine.Infrastructure.Live;
using Marten;
using Npgsql;

namespace Crawlstone.Engine.Features.Activity;

/// <summary>
/// Writes the queued records as they come, and what is left once every service has stopped.
/// </summary>
public sealed class RequestLogWriter(
    RequestQueue queue, IDocumentStore store, ILiveFeed live, TimeProvider time, ILogger<RequestLogWriter> logger)
    : BackgroundService, IHostedLifecycleService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    private static readonly TimeSpan LastWriteLimit = TimeSpan.FromSeconds(5);

    private const int BatchSize = 200;

    // Kept until it is written, so a database that is away for a moment costs no record
    private IReadOnlyList<RequestRecord> _batch = [];

    private bool HasWork => _batch.Count > 0 || queue.Count > 0;

    // Only now has every other service stopped, and with them the last work that leaves a record
    public async Task StoppedAsync(CancellationToken cancellationToken)
    {
        // Not the host's token: others may have used its time up, and what is not written now is lost
        using var limit = new CancellationTokenSource(LastWriteLimit, time);
        var isWritten = true;

        while (isWritten && HasWork)
        {
            isWritten = await TryWriteNextAsync(limit.Token);
        }
    }

    public Task StartingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (true)
        {
            if (!HasWork) await queue.WaitAsync(stoppingToken);

            // Not the stopping token: a write under way is finished
            var isWritten = await TryWriteNextAsync(CancellationToken.None);
            if (!isWritten) await Task.Delay(RetryDelay, time, stoppingToken);
        }
    }

    private async Task<bool> TryWriteNextAsync(CancellationToken cancellationToken)
    {
        if (_batch.Count == 0) _batch = queue.Take(BatchSize);
        ReportDropped();

        try
        {
            await WriteAsync(_batch, cancellationToken);
            _batch = [];
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "{Count} request records can't be written yet", _batch.Count);
            return false;
        }

        live.Publish(new LiveUpdate(LiveTopics.Requests));
        return true;
    }

    private async Task WriteAsync(IReadOnlyList<RequestRecord> records, CancellationToken cancellationToken)
    {
        try
        {
            await SaveAsync(records, cancellationToken);
        }
        catch (Exception exception) when (IsRefused(exception) && records.Count > 1)
        {
            // One of them is at fault, and alone it takes no other with it
            foreach (var record in records)
            {
                await WriteAsync([record], cancellationToken);
            }
        }
        catch (Exception exception) when (IsRefused(exception))
        {
            logger.LogWarning(exception, "The database refuses the record of request {RequestId}", records[0].Id);
        }
    }

    // Stored, not inserted: the write that failed as it committed may have arrived
    private async Task SaveAsync(IReadOnlyList<RequestRecord> records, CancellationToken cancellationToken)
    {
        await using var session = store.LightweightSession();
        session.StoreObjects(records);
        await session.SaveChangesAsync(cancellationToken);
    }

    private void ReportDropped()
    {
        var dropped = queue.TakeDropped();
        if (dropped > 0) logger.LogWarning("{Count} request records were dropped, since the queue was full", dropped);
    }

    // The record's own data, for which another try ends the same way: bad values, broken constraints, sizes
    private static bool IsRefused(Exception? exception) =>
        exception switch
        {
            null => false,
            PostgresException refused => refused.SqlState[..2] is "22" or "23" or "54",
            _ => IsRefused(exception.InnerException)
        };
}
