using System.Net;
using Flint.Features.Fetching.Addresses;

namespace Flint.Tests.Features.Fetching.Support;

// A machine with the addresses a test gives it
public sealed class FixedMachine(params IPAddress[] addresses) : IMachineAddresses
{
    bool IMachineAddresses.Contains(IPAddress address) => addresses.Contains(address);
}
