using System.Net;
using System.Net.Sockets;

namespace Crawlstone.Engine.Features.Extraction.Models;

/// <summary>
/// The way to a provider: through the host's forward proxy when it is on the internet, directly when it stands in
/// the private network, which that proxy doesn't reach.
/// </summary>
internal sealed class ModelEgress(IWebProxy proxy) : IWebProxy
{
    public ICredentials? Credentials
    {
        get => proxy.Credentials;
        set => proxy.Credentials = value;
    }

    public Uri? GetProxy(Uri destination) => IsBypassed(destination) ? null : proxy.GetProxy(destination);

    public bool IsBypassed(Uri host) => IsPrivate(host) || proxy.IsBypassed(host);

    // A name without a dot, such as `ollama`, is a neighbour's in the compose network
    private static bool IsPrivate(Uri host) =>
        host.IsLoopback
        || (IPAddress.TryParse(host.IdnHost, out var address)
            ? IsPrivate(address)
            : !host.IdnHost.Contains('.'));

    private static bool IsPrivate(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6) return IsPrivate(address.MapToIPv4());
        if (address.AddressFamily is AddressFamily.InterNetworkV6)
            return address.IsIPv6UniqueLocal || address.IsIPv6LinkLocal;

        return address.GetAddressBytes() is [10, ..]
            or [172, >= 16 and <= 31, ..]
            or [192, 168, ..]
            or [100, >= 64 and <= 127, ..]
            or [169, 254, ..];
    }
}
