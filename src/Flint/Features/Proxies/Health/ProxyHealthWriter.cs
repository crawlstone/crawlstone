namespace Flint.Features.Proxies.Health;

/// <summary>Writes the health of proxies every few seconds, at once after a failure, and as the host stops.</summary>
public sealed class ProxyHealthWriter(
    ProxyHealthLog log, ProxyHealthStorage storage, TimeProvider time, ILogger<ProxyHealthWriter> logger)
    : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);

    // Held from taking what is pending until it is written or given back, so no flush returns in between
    private readonly SemaphoreSlim _writing = new(1, 1);

    /// <summary>
    /// Writes what is pending once no other flush runs, or keeps it for the next time; never throws.
    /// </summary>
    public async Task FlushAsync(CancellationToken cancellationToken)
    {
        if (!await TryWaitForTurnAsync(cancellationToken)) return;

        try
        {
            await WritePendingAsync(cancellationToken);
        }
        finally
        {
            _writing.Release();
        }
    }

    // A caller that gives up leaves what is pending to the next flush
    private async Task<bool> TryWaitForTurnAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _writing.WaitAsync(cancellationToken);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    private async Task WritePendingAsync(CancellationToken cancellationToken)
    {
        var changes = log.Take();
        if (changes.Count == 0) return;

        try
        {
            await storage.WriteAsync(changes, cancellationToken);
        }
        catch (Exception exception)
        {
            log.Return(changes);
            logger.LogWarning(exception, "The health of proxies can't be written and is kept for the next time");
        }
    }

    /// <summary>Keeps the proxy from one site for a while; never throws.</summary>
    public async Task RestAtHostAsync(ProxyHostRest rest, CancellationToken cancellationToken)
    {
        try
        {
            await storage.RestAtHostAsync(rest, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "That a site refused the proxy {ProxyId} can't be written", rest.ProxyId);
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        await FlushAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, time);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            // Not the stopping token: a write cut off as it commits would be counted once more
            await FlushAsync(CancellationToken.None);
        }
    }
}
