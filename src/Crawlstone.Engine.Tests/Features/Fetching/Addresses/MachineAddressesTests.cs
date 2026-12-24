using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Fetching.Addresses;

namespace Crawlstone.Engine.Tests.Features.Fetching.Addresses;

public class MachineAddressesTests : UnitTestBase
{
    private readonly MachineAddresses _machine = new(new NetworkClock(TimeProvider.System));

    [Fact]
    public void Given_An_Address_Of_An_Interface_It_Is_The_Machines()
    {
        // Arrange
        var own = NetworkInterface
            .GetAllNetworkInterfaces()
            .SelectMany(network => network.GetIPProperties().UnicastAddresses)
            .Select(unicast => unicast.Address)
            .First(address => address.AddressFamily is AddressFamily.InterNetwork && !IPAddress.IsLoopback(address));

        // Act & Assert
        _machine.Contains(own).Should().BeTrue();
    }

    [Fact]
    public void Given_Another_Address_It_Is_Not()
    {
        // Arrange
        var other = IPAddress.Parse("93.184.215.14");

        // Act & Assert
        _machine.Contains(other).Should().BeFalse();
    }
}
