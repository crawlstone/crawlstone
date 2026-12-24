using System.Net;
using System.Net.NetworkInformation;

namespace Crawlstone.Engine.Features.Fetching.Addresses;

/// <summary>Read again after a minute, since a container joins networks while it runs.</summary>
internal sealed class MachineAddresses(NetworkClock clock) : IMachineAddresses
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(1);

    private readonly Lock _lock = new();

    private HashSet<IPAddress>? _addresses;

    private long _readAt;

    public bool Contains(IPAddress address)
    {
        lock (_lock)
        {
            if (_addresses is null || clock.Since(_readAt) >= Lifetime)
            {
                _addresses = Read();
                _readAt = clock.Now;
            }

            return _addresses.Contains(address);
        }
    }

    private static HashSet<IPAddress> Read() =>
    [
        .. NetworkInterface
            .GetAllNetworkInterfaces()
            .SelectMany(network => network.GetIPProperties().UnicastAddresses)
            .Select(unicast => unicast.Address)
    ];
}
