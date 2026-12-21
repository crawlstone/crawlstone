using System.Net;

namespace Flint.Features.Fetching.Addresses;

/// <summary>The addresses of the machine Flint runs on, a public one of a server included.</summary>
internal interface IMachineAddresses
{
    bool Contains(IPAddress address);
}
