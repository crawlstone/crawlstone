using System.Net;
using System.Net.Sockets;

namespace Crawlstone.Engine.Fetch.Addresses;

// Tells an address of the public internet from every other one
internal static class AddressRanges
{
    // The last four bytes of an address below it are the IPv4 address a NAT64 gateway dials
    private static readonly IPNetwork Nat64 = IPNetwork.Parse("64:ff9b::/96");

    // IPv6 goes by what is allowed, since most of its space has no meaning yet
    private static readonly IPNetwork GlobalV6 = IPNetwork.Parse("2000::/3");

    // Private, shared, loopback, link-local, documentation, benchmark, multicast, reserved, Azure's host agent
    private static readonly IPNetwork[] RefusedV4 =
    [
        IPNetwork.Parse("0.0.0.0/8"),
        IPNetwork.Parse("10.0.0.0/8"),
        IPNetwork.Parse("100.64.0.0/10"),
        IPNetwork.Parse("127.0.0.0/8"),
        IPNetwork.Parse("169.254.0.0/16"),
        IPNetwork.Parse("172.16.0.0/12"),
        IPNetwork.Parse("192.0.0.0/24"),
        IPNetwork.Parse("192.0.2.0/24"),
        IPNetwork.Parse("192.88.99.0/24"),
        IPNetwork.Parse("192.168.0.0/16"),
        IPNetwork.Parse("198.18.0.0/15"),
        IPNetwork.Parse("198.51.100.0/24"),
        IPNetwork.Parse("203.0.113.0/24"),
        IPNetwork.Parse("224.0.0.0/4"),
        IPNetwork.Parse("240.0.0.0/4"),
        IPNetwork.Parse("168.63.129.16/32")
    ];

    // Teredo and other protocol ranges, documentation, and 6to4, which holds an IPv4 address and is long retired
    private static readonly IPNetwork[] RefusedV6 =
    [
        IPNetwork.Parse("2001::/23"),
        IPNetwork.Parse("2001:db8::/32"),
        IPNetwork.Parse("2002::/16"),
        IPNetwork.Parse("3fff::/20")
    ];

    public static bool IsPublic(IPAddress address)
    {
        address = Unwrap(address);

        return address.AddressFamily is AddressFamily.InterNetwork
            ? !RefusedV4.Any(network => network.Contains(address))
            : GlobalV6.Contains(address) && !RefusedV6.Any(network => network.Contains(address));
    }

    // The IPv4 address an IPv6 form stands for, or the IPv6 address without its zone: where the connection ends up
    public static IPAddress Unwrap(IPAddress address)
    {
        if (address.AddressFamily is not AddressFamily.InterNetworkV6) return address;
        if (address.IsIPv4MappedToIPv6) return address.MapToIPv4();

        return Nat64.Contains(address)
            ? new IPAddress(address.GetAddressBytes().AsSpan(12))
            : new IPAddress(address.GetAddressBytes());
    }
}
