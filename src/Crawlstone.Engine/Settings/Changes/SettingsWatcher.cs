using Crawlstone.Engine.Settings.Options;
using Crawlstone.Engine.Settings.Storage;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Settings.Changes;

/// <summary>
/// Loads the settings before anything else starts, then follows the changes of every instance.
/// </summary>
public sealed class SettingsWatcher(
    SettingsStorage storage,
    StoredSettings settings,
    IOptions<SettingsWatcherOptions> options,
    TimeProvider time,
    ILogger<SettingsWatcher> logger) : BackgroundService, IHostedLifecycleService
{
    /// <summary>
    /// How long a change can take to apply when its notification was lost.
    /// </summary>
    public static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30);

    public static readonly TimeSpan ReconnectDelay = TimeSpan.FromSeconds(5);

    // One while the database can't be read, so an outage is one warning and not one per attempt
    private int _failing;

    // Loads before any request or message; fails with the database down, or the replaced configured values would apply
    public async Task StartingAsync(CancellationToken cancellationToken)
    {
        await storage.EnsureCreatedAsync(cancellationToken);
        await settings.ReloadAsync(cancellationToken);
    }

    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.WhenAll(ListenAsync(stoppingToken), PollAsync(stoppingToken));

    // Reloads once it listens too, so a change between the first load and the listening isn't missed
    private async Task ListenAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await TryAsync(
                () => storage.ListenAsync(ReloadAsync, options.Value.Heartbeat, stoppingToken), stoppingToken);
            await WaitAsync(ReconnectDelay, stoppingToken);
        }
    }

    // For a connection that broke without a sign, and a secret whose key arrives late
    private async Task PollAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await WaitAsync(PollInterval, stoppingToken);
            await TryAsync(() => ReloadAsync(stoppingToken), stoppingToken);
        }
    }

    private async Task ReloadAsync(CancellationToken cancellationToken)
    {
        await settings.ReloadAsync(cancellationToken);
        Interlocked.Exchange(ref _failing, 0);
    }

    private async Task TryAsync(Func<Task> work, CancellationToken stoppingToken)
    {
        try
        {
            await work();
        }
        catch (Exception exception)
        {
            if (stoppingToken.IsCancellationRequested) return;

            var level = Interlocked.Exchange(ref _failing, 1) == 0
                ? LogLevel.Warning
                : LogLevel.Debug;

            logger.Log(level, exception, "The settings can't be read, so the last ones stay in force");
        }
    }

    private async Task WaitAsync(TimeSpan delay, CancellationToken stoppingToken) =>
        await Task
            .Delay(delay, time, stoppingToken)
            .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
}
