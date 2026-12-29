using System.Net;
using Crawlstone.Engine.Fetch.Addresses;
using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Options;
using Crawlstone.Engine.Tests.Testing.Security;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Fetch.Addresses;

public class AddressGuardTests : UnitTestBase
{
    private const string Host = "guarded.example";

    private static readonly IPAddress Public = IPAddress.Parse("93.184.215.14");

    private static readonly IPAddress PublicV6 = IPAddress.Parse("2606:4700:4700::1111");

    // On the internet, and the one of the server Crawlstone runs on
    private static readonly IPAddress Own = IPAddress.Parse("93.184.215.99");

    private static readonly IPAddress OwnV6 = IPAddress.Parse("2606:4700:4700::99");

    private static readonly IPAddress Private = IPAddress.Parse("10.0.0.7");

    private readonly SiteResolver _resolver = new();

    private readonly FixedOptions<FetchingOptions> _options = new(new FetchingOptions());

    private AddressGuard Guard => new(_resolver, new FixedMachine(Own, OwnV6), _options);

    public static TheoryData<string> RefusedLiterals => RefusedHosts.All;

    [Theory]
    [MemberData(nameof(RefusedLiterals))]
    public async Task Given_A_Refused_Host_Neither_Way_Out_Is_Open(string host)
    {
        // Arrange
        var guard = Guard;
        var direct = () => guard.ResolveAsync(host, 80, Ct) as Task;
        var proxied = () => guard.EnsureProxiedAsync(host, 80, Ct);

        // Act & Assert
        await direct.Assert.FailsWithAsync(ErrorCode.BlockedAddress);
        await proxied.Assert.FailsWithAsync(ErrorCode.BlockedAddress);
    }

    [Fact]
    public async Task Given_A_Name_With_Both_Kinds_Of_Address_Only_The_Public_Ones_Are_Dialed()
    {
        // Arrange
        _resolver.Answer(Host, [Private, Public, PublicV6]);

        // Act
        var addresses = await Guard.ResolveAsync(Host, 443, Ct);

        // Assert
        addresses.Should().Equal(Public, PublicV6);
    }

    [Fact]
    public async Task Given_A_Name_With_Both_Kinds_Of_Address_A_Proxy_May_Not_Choose()
    {
        // Arrange
        _resolver.Answer(Host, [Private, Public]);
        var check = () => Guard.EnsureProxiedAsync(Host, 443, Ct);

        // Act & Assert
        await check.Assert.FailsWithAsync(ErrorCode.BlockedAddress);
    }

    [Fact]
    public async Task Given_A_Name_With_Private_Addresses_Alone_It_Is_Refused()
    {
        // Arrange
        _resolver.Answer(Host, [Private, IPAddress.IPv6Loopback]);
        var resolve = () => Guard.ResolveAsync(Host, 443, Ct) as Task;

        // Act & Assert
        await resolve.Assert.FailsWithAsync(ErrorCode.BlockedAddress);
    }

    [Fact]
    public async Task Given_An_Unknown_Name_It_Is_Not_Found()
    {
        // Arrange
        var resolve = () => Guard.ResolveAsync(Host, 443, Ct) as Task;

        // Act & Assert
        await resolve.Assert.FailsWithAsync(ErrorCode.DnsFailed);
    }

    [Fact]
    public async Task Given_An_Unknown_Name_A_Proxy_May_Look_It_Up()
    {
        // Arrange
        var check = () => Guard.EnsureProxiedAsync(Host, 443, Ct);

        // Act & Assert
        await check.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Given_An_Unknown_Name_That_Must_Be_Known_No_Proxy_May_Look_It_Up()
    {
        // Arrange
        var check = () => Guard.EnsureProxiedAsync(Host, 443, Ct, mustBeKnown: true);

        // Act & Assert
        await check.Assert.FailsWithAsync(ErrorCode.DnsFailed);
    }

    [Theory]
    [InlineData(22)]
    [InlineData(25)]
    [InlineData(81)]
    [InlineData(1023)]
    [InlineData(3306)]
    [InlineData(5432)]
    [InlineData(6379)]
    [InlineData(9200)]
    [InlineData(11211)]
    [InlineData(27017)]
    public async Task Given_A_Port_Of_Another_Service_It_Is_Refused_Before_Any_Lookup(int port)
    {
        // Arrange
        _resolver.Answer(Host, [Public]);
        var guard = Guard;
        var direct = () => guard.ResolveAsync(Host, port, Ct) as Task;
        var proxied = () => guard.EnsureProxiedAsync(Host, port, Ct);

        // Act & Assert
        await direct.Assert.FailsWithAsync(ErrorCode.BlockedAddress);
        await proxied.Assert.FailsWithAsync(ErrorCode.BlockedAddress);
        _resolver.Lookups.Should().BeEmpty();
    }

    [Theory]
    [InlineData(80)]
    [InlineData(443)]
    [InlineData(1024)]
    [InlineData(8080)]
    [InlineData(65535)]
    public async Task Given_A_Port_Sites_Use_It_Is_Open(int port)
    {
        // Arrange
        _resolver.Answer(Host, [Public]);

        // Act
        var addresses = await Guard.ResolveAsync(Host, port, Ct);

        // Assert
        addresses.Should().Equal(Public);
    }

    [Theory]
    [InlineData("guarded.example", 8080)]
    [InlineData("GUARDED.example.", 80)]
    [InlineData("guarded.example:81", 81)]
    [InlineData("guarded.example:5432", 5432)]
    public async Task Given_An_Allowed_Private_Host_It_Is_Open(string entry, int port)
    {
        // Arrange
        _resolver.Answer(Host, [Private]);
        _options.Value.AllowedPrivateHosts = [entry];

        // Act
        var addresses = await Guard.ResolveAsync(Host, port, Ct);

        // Assert
        addresses.Should().Equal(Private);
    }

    [Theory]
    [InlineData("guarded.example", 5432)]
    [InlineData("guarded.example:81", 80)]
    [InlineData("example", 80)]
    [InlineData("10.0.0.7", 80)]
    [InlineData("sub.guarded.example", 80)]
    public async Task Given_An_Entry_For_Something_Else_The_Host_Stays_Refused(string entry, int port)
    {
        // Arrange
        _resolver.Answer(Host, [Private]);
        _options.Value.AllowedPrivateHosts = [entry];
        var resolve = () => Guard.ResolveAsync(Host, port, Ct) as Task;

        // Act & Assert
        await resolve.Assert.FailsWithAsync(ErrorCode.BlockedAddress);
    }

    [Theory]
    [InlineData("[fd00::1]:8080", 8080)]
    [InlineData("fd00::1", 443)]
    public async Task Given_An_Allowed_IPv6_Address_It_Is_Open(string entry, int port)
    {
        // Arrange
        _options.Value.AllowedPrivateHosts = [entry];

        // Act
        var addresses = await Guard.ResolveAsync("[fd00::1]", port, Ct);

        // Assert
        addresses.Should().Equal(IPAddress.Parse("fd00::1"));
    }

    [Theory]
    [InlineData("93.184.215.99")]
    [InlineData("[64:ff9b::93.184.215.99]")]
    [InlineData("[2606:4700:4700::99]")]
    [InlineData("[2606:4700:4700::99%1]")]
    public async Task Given_The_Servers_Own_Public_Address_It_Is_Refused(string host)
    {
        // Arrange
        var guard = Guard;
        var direct = () => guard.ResolveAsync(host, 80, Ct) as Task;
        var proxied = () => guard.EnsureProxiedAsync(host, 80, Ct);

        // Act & Assert
        await direct.Assert.FailsWithAsync(ErrorCode.BlockedAddress);
        await proxied.Assert.FailsWithAsync(ErrorCode.BlockedAddress);
    }

    [Theory]
    [InlineData("93.184.215.14")]
    [InlineData("93.184.215.7/24")]
    [InlineData(" 93.184.0.0/16 ")]
    public async Task Given_An_Address_The_Owner_Refuses_It_Is_Not_Dialed(string entry)
    {
        // Arrange
        _resolver.Answer(Host, [Public, PublicV6]);
        _options.Value.RefusedAddresses = [entry];

        // Act
        var addresses = await Guard.ResolveAsync(Host, 443, Ct);

        // Assert
        addresses.Should().Equal(PublicV6);
    }

    [Fact]
    public async Task Given_A_Name_Longer_Than_DNS_Allows_It_Is_Not_Found()
    {
        // Arrange
        var name = string.Join('.', Enumerable.Repeat(new string('a', 62), 4)) + ".aaa";
        var guard = new AddressGuard(new DnsHostResolver(), new FixedMachine(), _options);
        var resolve = () => guard.ResolveAsync(name, 80, Ct) as Task;

        // Act & Assert
        await resolve.Assert.FailsWithAsync(ErrorCode.DnsFailed);
    }
}
