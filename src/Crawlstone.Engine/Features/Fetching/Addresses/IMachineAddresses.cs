using System.Net;

namespace Crawlstone.Engine.Features.Fetching.Addresses;

// The addresses of the machine Crawlstone runs on, a public one of a server included
internal interface IMachineAddresses
{
    bool Contains(IPAddress address);
}
