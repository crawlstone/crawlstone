using System.Net;
using Crawlstone.Engine.Features.Fetching.Addresses;

namespace Crawlstone.Tests.Features.Fetching.Support;

// A machine with the addresses a test gives it
public sealed class FixedMachine(params IPAddress[] addresses) : IMachineAddresses
{
    bool IMachineAddresses.Contains(IPAddress address) => addresses.Contains(address);
}
