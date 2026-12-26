using System.Net;
using Crawlstone.Engine.Fetching.Addresses;

namespace Crawlstone.Engine.Tests.Fetching.Support;

// A machine with the addresses a test gives it
public sealed class FixedMachine(params IPAddress[] addresses) : IMachineAddresses
{
    bool IMachineAddresses.Contains(IPAddress address) => addresses.Contains(address);
}
