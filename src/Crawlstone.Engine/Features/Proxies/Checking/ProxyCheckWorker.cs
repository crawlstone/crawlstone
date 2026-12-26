using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Proxies.Checking;

/// <summary>
/// Tests the queued proxies, each proxy whose rest is over, and again those that failed a suspicion.
/// </summary>
public sealed class ProxyCheckWorker(
    ProxyChecks checks, ProxyCatalog catalog, TimeProvider time, ILogger<ProxyCheckWorker> logger)
    : BackgroundService
{
    /// <summary>
    /// How often due tests are queued, so a rested proxy comes back about this much late.
    /// </summary>
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Queues the test of every proxy that is owed one, has finished its rest or is still suspected.
    /// </summary>
    public async Task WakeAsync(CancellationToken cancellationToken)
    {
        await checks.EnqueueRestedAsync(cancellationToken);
        await checks.EnqueueOwedAsync(cancellationToken);
        await checks.EnqueueSuspectedAsync(cancellationToken);
        var proxies = await catalog.ListAsync(cancellationToken);
        ProxiesTelemetry.RecordHealthy(proxies.Count(proxy => proxy.IsAvailable));
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.WhenAll(TestAsync(stoppingToken), WatchAsync(stoppingToken));

    private async Task TestAsync(CancellationToken stoppingToken)
    {
        var parallel = new ParallelOptions
        {
            CancellationToken = stoppingToken,
            MaxDegreeOfParallelism = ProxyChecks.MostAtOnce
        };

        await Parallel.ForEachAsync(checks.WaitingAsync(stoppingToken), parallel, TryTestAsync);
    }

    private async ValueTask TryTestAsync(WaitingCheck check, CancellationToken cancellationToken)
    {
        try
        {
            await checks.RunWaitingAsync(check, cancellationToken);
        }
        catch (CrawlstoneException)
        {
            // Removed since, or the test page was
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "The proxy {ProxyId} can't be tested", check.Id);
        }
    }

    private async Task WatchAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, time);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await WakeAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(exception, "The rested proxies can't be read, the next round tries again");
            }
        }
    }
}
