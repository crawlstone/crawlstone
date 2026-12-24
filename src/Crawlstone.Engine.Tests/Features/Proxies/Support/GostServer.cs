using System.Text.RegularExpressions;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Features.Proxies.Support;

// A real proxy in the network of the tests, where the site is on the loopback address, with and without a password
public sealed partial class GostServer : IAsyncLifetime
{
    // No secret: it opens this container alone
    public const string User = "puser";

    public const string Password = "ppass-of-the-test";

    private const string Image = "gogost/gost:3.3.3";

    // Each takes a free port itself: one chosen here could be gone when gost asks for it, and then gost ends
    private static readonly (string Name, string Address)[] Services =
    [
        ("http", "http://127.0.0.1:0"),
        ("socks5", "socks5://127.0.0.1:0"),
        ("http login", $"http://{User}:{Password}@127.0.0.1:0"),
        ("socks5 login", $"socks5://{User}:{Password}@127.0.0.1:0")
    ];

    private readonly Dictionary<string, int> _ports = [];

    private IContainer _container = null!;

    public async ValueTask InitializeAsync()
    {
        var allListen = Enumerable
            .Range(0, Services.Length)
            .Aggregate(
                Wait.ForUnixContainer(),
                (wait, number) => wait.UntilMessageIsLogged($"listening on .*\"service-{number}\""));

        var builder = new ContainerBuilder(Image)
            .WithCreateParameterModifier(container => container.HostConfig!.NetworkMode = "host")
            .WithCommand([.. Services.SelectMany(service => new[] { "-L", service.Address })])
            .WithWaitStrategy(allListen);

        _container = SiteHosts.All
            .Aggregate(builder, (known, host) => known.WithExtraHost(host, "127.0.0.1"))
            .Build();

        await _container.StartAsync();

        foreach (Match listening in Listening().Matches(await LogAsync()))
        {
            var service = Services[int.Parse(listening.Groups["service"].Value)];
            _ports[service.Name] = int.Parse(listening.Groups["port"].Value);
        }
    }

    public Uri AddressOf(string scheme, bool withLogin) =>
        new($"{scheme}://127.0.0.1:{_ports[withLogin ? $"{scheme} login" : scheme]}");

    public async Task<string> LogAsync()
    {
        var (output, errors) = await _container.GetLogsAsync();
        return output + errors;
    }

    // One line for each service, numbered in the order they were given
    [GeneratedRegex("""listening on 127\.0\.0\.1:(?<port>\d+)/.*"service-(?<service>\d)""")]
    private static partial Regex Listening();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}
