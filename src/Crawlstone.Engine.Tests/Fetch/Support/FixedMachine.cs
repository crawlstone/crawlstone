using System.Net;
using Crawlstone.Engine.Fetch.Addresses;

namespace Crawlstone.Engine.Tests.Fetch.Support;

// A machine with the addresses a test gives it
public sealed class FixedMachine(params IPAddress[] addresses) : IMachineAddresses
{
    bool IMachineAddresses.Contains(IPAddress address) => addresses.Contains(address);
}
