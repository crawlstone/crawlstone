using Microsoft.Extensions.Hosting;

namespace Crawlstone.Engine.Tests.Testing.Fixtures;

// Knows a host from before its start, whether or not the start succeeds
public sealed class BuiltHost : IHostedService, IAsyncDisposable
{
    private IHost? _host;

    public BuiltHost Take(IHost host)
    {
        _host = host;
        return this;
    }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    // The host disposes this one in turn, which then has nothing left to do
    public async ValueTask DisposeAsync()
    {
        var host = _host;
        _host = null;

        if (host is IAsyncDisposable ended) await ended.DisposeAsync();
    }
}
