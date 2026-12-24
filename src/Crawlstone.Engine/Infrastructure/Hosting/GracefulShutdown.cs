using Wolverine.Runtime;

namespace Crawlstone.Engine.Infrastructure.Hosting;

/// <summary>
/// Lets requests and messages end before any service stops. The host stops its services one after the other, and Chrome
/// would go before the pages that are open in it.
/// </summary>
public sealed class GracefulShutdown(
    IHostApplicationLifetime lifetime, ShutdownSignal shutdown, ShutdownOptions options, RunningRequests requests,
    IWolverineRuntime messages)
    : IHostedLifecycleService
{
    private readonly Lock _changing = new();

    private Task? _drain;

    // A host can be stopped twice at once, and both stops wait for the same work
    public Task StoppingAsync(CancellationToken cancellationToken)
    {
        lock (_changing)
        {
            return _drain ??= DrainAsync();
        }
    }

    private async Task DrainAsync()
    {
        // Not under the lock of the first stop
        await Task.Yield();

        var ended = requests.DrainAsync();

        // Whoever stops the host without a signal hasn't told the others yet
        lifetime.StopApplication();

        var work = Task.WhenAll(ended, StopMessagesAsync());
        await WaitAsync(work, options.GracePeriod);

        if (!work.IsCompleted)
        {
            await shutdown.EndGraceAsync();
            await WaitAsync(work, ShutdownOptions.Unwinding);
        }

        if (work.IsCompleted) await work;
    }

    // Takes no further message and waits for the handlers. The host's own call joins this one
    private Task StopMessagesAsync() =>
        messages is IHostedService service
            ? service.StopAsync(CancellationToken.None)
            : Task.CompletedTask;

    // The real time: the clock of a test stands still while its host stops
    private static async Task WaitAsync(Task work, TimeSpan limit)
    {
        using var over = new CancellationTokenSource();
        await Task.WhenAny(work, Task.Delay(limit, TimeProvider.System, over.Token));
        await over.CancelAsync();
    }

    public Task StartingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
