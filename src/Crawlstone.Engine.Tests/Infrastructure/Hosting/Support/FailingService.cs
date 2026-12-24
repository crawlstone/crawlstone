using Microsoft.Extensions.Hosting;

namespace Crawlstone.Engine.Tests.Infrastructure.Hosting.Support;

// Throws at its start or its stop, where it is given a message for it
public sealed record FailingService(string? OnStart = null, string? OnStop = null) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) => EndWith(OnStart);

    public Task StopAsync(CancellationToken cancellationToken) => EndWith(OnStop);

    private static Task EndWith(string? message) =>
        message is null
            ? Task.CompletedTask
            : Task.FromException(new InvalidOperationException(message));
}
