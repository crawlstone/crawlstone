using System.Net;

namespace Crawlstone.Features.Fetching.Addresses;

/// <summary>The addresses of the machine Crawlstone runs on, a public one of a server included.</summary>
internal interface IMachineAddresses
{
    bool Contains(IPAddress address);
}
