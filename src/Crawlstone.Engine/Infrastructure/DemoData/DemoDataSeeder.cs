namespace Crawlstone.Engine.Infrastructure.DemoData;

/// <summary>
/// Seeds every feature's demo data once the app has started, when it was asked to with `--seed-demo` and runs in
/// Development. Anywhere else the ask is logged and ignored.
/// </summary>
internal sealed class DemoDataSeeder(
    IEnumerable<IDemoData> data, IHostEnvironment environment, IConfiguration configuration,
    ILogger<DemoDataSeeder> logger)
    : IHostedLifecycleService
{
    public const string Setting = "seed-demo";

    // A bare flag never reaches the configuration, or takes the next flag as its value; `--seed-demo=true` does neither
    private bool IsAsked =>
        Environment.GetCommandLineArgs().Contains($"--{Setting}")
        || (bool.TryParse(configuration[Setting], out var asked) && asked);

    public async Task StartedAsync(CancellationToken cancellationToken)
    {
        if (!IsAsked) return;

        if (!environment.IsDevelopment())
        {
            logger.LogWarning("Demo data is for Development only, nothing was seeded");
            return;
        }

        foreach (var feature in data)
        {
            await feature.SeedAsync(cancellationToken);
        }

        logger.LogInformation("Demo data is seeded");
    }

    public Task StartingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
