using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Testing.Site;

// A real server inside the test process on a free loopback port, answering by the Host header
public sealed class TestSite : IAsyncDisposable
{
    public const string Loopback = "127.0.0.1";

    private readonly ConcurrentDictionary<string, SiteHost> _hosts = new();

    private readonly WebApplication _app;

    public TestSite()
    {
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
        builder.WebHost.UseKestrelCore().ConfigureKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0));

        _app = builder.Build();
        _app.Run(context => Host(context.Request.Host.Host).HandleAsync(context));
    }

    public int Port { get; private set; }

    public async Task StartAsync()
    {
        await _app.StartAsync();

        var addresses = _app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!;
        Port = new Uri(addresses.Addresses.Single()).Port;
    }

    public SiteHost Host(string name) => _hosts.GetOrAdd(name, key => new SiteHost(key, () => Port));

    public ValueTask DisposeAsync() => _app.DisposeAsync();
}
