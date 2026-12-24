using System.Net;
using System.Net.Sockets;
using Crawlstone.Engine.Infrastructure.Errors;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Features.Fetching.Addresses;

/// <summary>Keeps every server-side request on the public internet (docs/plan/20-fetch-engine.md §4.1).</summary>
internal sealed class AddressGuard(
    IHostResolver resolver, IMachineAddresses machine, IOptionsMonitor<FetchingOptions> options)
{
    private const int FirstUnprivilegedPort = 1024;

    // Databases and caches that answer anyone who reaches them
    private static readonly HashSet<int> ServicePorts = [3306, 5432, 6379, 9200, 11211, 27017];

    /// <summary>
    /// The addresses of a host that may be dialed. Dial these and never the name, or a second DNS answer decides.
    /// </summary>
    public async Task<IReadOnlyList<IPAddress>> ResolveAsync(
        string host, int port, CancellationToken cancellationToken)
    {
        var name = ParseHost(host);
        if (IsAllowedPrivate(name, port)) return await LookUpAsync(name, cancellationToken);

        EnsurePort(name, port);
        var addresses = await LookUpAsync(name, cancellationToken);

        var allowed = addresses
            .Where(IsOpen)
            .ToList();

        return allowed.Count > 0
            ? allowed
            : throw NotPublic(name);
    }

    /// <summary>
    /// The check for a proxy, which resolves the name itself: any private answer from here is refused, and a name
    /// unknown here is the proxy's to judge.
    /// </summary>
    public async Task EnsureProxiedAsync(string host, int port, CancellationToken cancellationToken)
    {
        var name = ParseHost(host);
        if (IsAllowedPrivate(name, port)) return;

        EnsurePort(name, port);
        var addresses = await LookUpOrNoneAsync(name, cancellationToken);
        if (addresses.Any(address => !IsOpen(address))) throw NotPublic(name);
    }

    /// <summary>
    /// The addresses of a proxy, none when its name is unknown here. Its port is the owner's choice, and so is a
    /// private address where that one is allowed.
    /// </summary>
    public async Task<IReadOnlyList<IPAddress>> ResolveProxyAsync(
        string host, bool mayBePrivate, CancellationToken cancellationToken)
    {
        var name = ParseHost(host);
        var addresses = await LookUpOrNoneAsync(name, cancellationToken);

        return mayBePrivate || addresses.All(IsOpen)
            ? addresses
            : throw NotPublic(name);
    }

    /// <summary>
    /// Whether an address is public. Crawlstone's own server is on the internet too, and what listens there takes a
    /// call from inside for a trusted one.
    /// </summary>
    public bool IsOpen(IPAddress address)
    {
        var dialed = AddressRanges.Unwrap(address);

        return AddressRanges.IsPublic(dialed)
            && !machine.Contains(dialed)
            && !options.CurrentValue.RefusedAddresses
                .Select(RefusedNetwork.Parse)
                .Any(network => network?.Contains(dialed) is true);
    }

    private static HostName ParseHost(string host) =>
        HostName.Parse(host) ?? throw Refused("The address has no valid host name");

    private bool IsAllowedPrivate(HostName host, int port) =>
        options.CurrentValue.AllowedPrivateHosts
            .Select(AllowedHost.Parse)
            .Any(allowed => allowed is not null
                && allowed.Matches(host, port)
                && (allowed.Port is not null || IsWebPort(port)));

    private static void EnsurePort(HostName host, int port)
    {
        if (!IsWebPort(port)) throw Refused($"Crawlstone doesn't connect to port {port} of {host.Name}");
    }

    private static bool IsWebPort(int port) =>
        port is 80 or 443 || (port >= FirstUnprivilegedPort && !ServicePorts.Contains(port));

    private async Task<IReadOnlyList<IPAddress>> LookUpAsync(HostName host, CancellationToken cancellationToken)
    {
        var addresses = await LookUpOrNoneAsync(host, cancellationToken);

        return addresses.Count > 0
            ? addresses
            : throw new CrawlstoneException(
                new CrawlstoneError(ErrorCode.DnsFailed, $"The host {host.Name} was not found"));
    }

    private async Task<IReadOnlyList<IPAddress>> LookUpOrNoneAsync(
        HostName host, CancellationToken cancellationToken)
    {
        if (host.Literal is not null) return [host.Literal];

        try
        {
            return await resolver.ResolveAsync(host.Name, cancellationToken);
        }
        catch (Exception exception) when (exception is SocketException or ArgumentException)
        {
            // The second for a name longer than DNS can ask for
            return [];
        }
    }

    private static CrawlstoneException NotPublic(HostName host) =>
        Refused($"The address of {host.Name} is off limits: it is private or belongs to Crawlstone's own server");

    private static CrawlstoneException Refused(string message) =>
        new(new CrawlstoneError(ErrorCode.BlockedAddress, message));
}
