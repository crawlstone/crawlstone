namespace Flint.Features.Settings;

/// <summary>
/// Loads the settings before anything else starts, so no request or message runs without them, then follows the
/// changes of every instance.
/// </summary>
public sealed class SettingsWatcher(
    SettingsStorage storage, StoredSettings settings, TimeProvider time, ILogger<SettingsWatcher> logger)
    : BackgroundService, IHostedLifecycleService
{
    // How late a change can be when its notification was lost
    public static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30);

    // How long the listening connection may stay silent before it is checked, in real time
    public static readonly TimeSpan Heartbeat = TimeSpan.FromSeconds(30);

    public static readonly TimeSpan ReconnectDelay = TimeSpan.FromSeconds(5);

    // One while the database can't be read, so an outage is one warning and not one per attempt
    private int _failing;

    // Throws when the database is down: Flint doesn't start on settings an administrator replaced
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
            await TryAsync(() => storage.ListenAsync(ReloadAsync, Heartbeat, stoppingToken), stoppingToken);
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
