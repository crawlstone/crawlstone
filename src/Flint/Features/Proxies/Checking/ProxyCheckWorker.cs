using Flint.Features.Proxies.Health;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Proxies.Checking;

/// <summary>Tests what waits for it and every proxy whose rest is over.</summary>
public sealed class ProxyCheckWorker(
    ProxyChecks checks, ProxyHealthStorage health, ProxyCatalog catalog, TimeProvider time,
    ILogger<ProxyCheckWorker> logger)
    : BackgroundService
{
    // How late a rested proxy comes back at most
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    // An import of thousands must not keep the network busy
    private const int MostAtOnce = 10;

    /// <summary>Queues the test of every proxy whose rest is over.</summary>
    public async Task WakeAsync(CancellationToken cancellationToken)
    {
        checks.Enqueue(await health.TakeRestedAsync(cancellationToken));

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
            MaxDegreeOfParallelism = MostAtOnce
        };

        await Parallel.ForEachAsync(checks.WaitingAsync(stoppingToken), parallel, TryTestAsync);
    }

    private async ValueTask TryTestAsync(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await checks.RunAsync(id, cancellationToken);
        }
        catch (FlintException)
        {
            // Removed since, or the test page was
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "The proxy {ProxyId} can't be tested", id);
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
