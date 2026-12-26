using System.Net;

namespace Crawlstone.Engine.Fetch.Addresses;

// The addresses of the machine Crawlstone runs on, a public one of a server included
internal interface IMachineAddresses
{
    bool Contains(IPAddress address);
}
