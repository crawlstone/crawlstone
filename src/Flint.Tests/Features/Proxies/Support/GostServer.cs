using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Flint.Tests.Testing.Site;

namespace Flint.Tests.Features.Proxies.Support;

// A real proxy in the network of the tests, where the site is on the loopback address, with and without a password
public sealed class GostServer : IAsyncLifetime
{
    // No secret: it opens this container alone
    public const string User = "puser";

    public const string Password = "ppass-of-the-test";

    private const string Image = "gogost/gost:3.3.3";

    private readonly Dictionary<string, int> _ports = [];

    private IContainer _container = null!;

    public async ValueTask InitializeAsync()
    {
        string[] schemes = ["http", "socks5"];
        var services = new List<string>();

        foreach (var scheme in schemes)
        {
            _ports[scheme] = DeadPorts.Next();
            _ports[$"{scheme} login"] = DeadPorts.Next();
            services.AddRange("-L", $"{scheme}://127.0.0.1:{_ports[scheme]}");
            services.AddRange("-L", $"{scheme}://{User}:{Password}@127.0.0.1:{_ports[$"{scheme} login"]}");
        }

        var builder = new ContainerBuilder(Image)
            .WithCreateParameterModifier(container => container.HostConfig!.NetworkMode = "host")
            .WithCommand([.. services])
            .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("listening on"));

        _container = SiteHosts.All
            .Aggregate(builder, (known, host) => known.WithExtraHost(host, "127.0.0.1"))
            .Build();

        await _container.StartAsync();
    }

    public Uri AddressOf(string scheme, bool withLogin) =>
        new($"{scheme}://127.0.0.1:{_ports[withLogin ? $"{scheme} login" : scheme]}");

    public async Task<string> LogAsync()
    {
        var (output, errors) = await _container.GetLogsAsync();
        return output + errors;
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}
