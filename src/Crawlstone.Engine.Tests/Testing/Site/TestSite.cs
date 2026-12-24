using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Testing.Site;

// A real server inside the test process on free loopback ports, answering for made-up hosts by their Host header
public sealed class TestSite : IAsyncDisposable
{
    private readonly ConcurrentDictionary<string, SiteHost> _hosts = new();

    private readonly X509Certificate2 _certificate = SiteCertificate.Create();

    private readonly WebApplication _app;

    private int _numbered;

    private int _port;

    private int _securePort;

    private int _oldSecurePort;

    public TestSite()
    {
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
        builder.WebHost.UseKestrelCore().UseKestrelHttpsConfiguration();
        builder.WebHost.ConfigureKestrel(kestrel =>
        {
            kestrel.Listen(IPAddress.Loopback, 0);
            kestrel.Listen(IPAddress.Loopback, 0, listen => listen.UseHttps(_certificate));
            kestrel.Listen(IPAddress.Loopback, 0, listen =>
            {
                listen.Protocols = HttpProtocols.Http1;
                listen.UseHttps(_certificate);
            });

            // As sites do that write a name with an umlaut into a redirect
            kestrel.ResponseHeaderEncodingSelector = _ => Encoding.UTF8;

            // An endless page stops when its reader does, not when the server loses patience
            kestrel.Limits.MinResponseDataRate = null;
        });

        _app = builder.Build();
        _app.UseWebSockets();
        _app.Run(HandleAsync);
    }

    public SiteResolver Resolver { get; } = new();

    public int Port => _port;

    // Requests of every host, those for a name the site doesn't have included
    public IReadOnlyList<SiteRequest> Requests =>
    [
        .. _hosts.Values
            .SelectMany(host => host.Requests)
            .OrderBy(request => request.At)
    ];

    public async Task StartAsync()
    {
        await _app.StartAsync();

        var ports = _app.Services
            .GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!
            .Addresses
            .Select(address => new Uri(address).Port)
            .ToList();

        // In the order they were opened
        (_port, _securePort, _oldSecurePort) = (ports[0], ports[1], ports[2]);
    }

    public SiteHost Host(string name) => _hosts.GetOrAdd(name, key => new SiteHost(key, PortOf, () => _oldSecurePort));

    // A host no other test touches
    public SiteHost NewHost() => Host(SiteHosts.Numbered(Interlocked.Increment(ref _numbered)));

    private int PortOf(bool isSecure) => isSecure ? _securePort : _port;

    private Task HandleAsync(HttpContext context) => Host(context.Request.Host.Host).HandleAsync(context);

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        _certificate.Dispose();
    }
}
