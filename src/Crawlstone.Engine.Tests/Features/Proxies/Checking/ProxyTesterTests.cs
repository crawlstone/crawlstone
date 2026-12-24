using Crawlstone.Engine.Features.Proxies.Checking;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Features.Proxies.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Features.Proxies.Checking;

public class ProxyTesterTests(ProxiesFixture fixture) : ProxiesTestBase(fixture)
{
    private const string Password = "hunter2-of-the-test";

    [Fact]
    public async Task Given_A_Proxy_That_Reaches_The_Test_Page_It_Passes()
    {
        // Arrange
        await using var proxy = new TestProxy(Proxy.User, Password);

        // Act
        var test = await TestAsync(proxy.Address, Password);

        // Assert
        test.Outcome.Should().Be(ProxyTestOutcome.Passed);
    }

    [Fact]
    public async Task Given_Another_Password_The_Proxy_Rejects_It()
    {
        // Arrange
        await using var proxy = new TestProxy(Proxy.User, Password);

        // Act
        var test = await TestAsync(proxy.Address, "another");

        // Assert
        test.Outcome.Should().Be(ProxyTestOutcome.WrongPassword);
        test.Message.Should().Be("The proxy rejected the credentials");
    }

    [Fact]
    public async Task Given_A_Proxy_That_Refuses_Every_Site_It_Fails()
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            RefuseWith = 502
        };

        // Act
        var test = await TestAsync(proxy.Address);

        // Assert
        test.Outcome.Should().Be(ProxyTestOutcome.Failed);
    }

    [Fact]
    public async Task Given_A_Test_Page_That_Is_Down_The_Proxy_Is_Not_Blamed()
    {
        // Arrange
        await using var proxy = new TestProxy();
        Settings.TestUrl = $"http://{Site.NewHost().Name}:{DeadPorts.Next()}/";
        var id = await AddAsync(DetailsOf(proxy.Address));

        // Act
        var test = await Proxies.TestAsync(id, Ct);

        // Assert
        var state = await StateOfAsync(id);
        test.Outcome.Should().Be(ProxyTestOutcome.Unknown);
        state.IsAvailable.Should().BeTrue();
        state.Health!.LastCheck!.Passed.Should().BeNull();
    }

    [Theory]
    [InlineData("http://10.255.255.1:3128")]
    [InlineData("socks5://169.254.169.254:80")]
    [InlineData("http://[::1]:5432")]
    public async Task Given_A_Private_Address_Nobody_Allowed_The_Proxy_Is_Not_Dialed(string address)
    {
        // Act
        var test = await TestAsync(new Uri(address));

        // Assert
        test.Outcome.Should().Be(ProxyTestOutcome.Failed);
        test.Message.Should().Be("The proxy's address is off limits: it is private or Crawlstone's own");
    }

    [Fact]
    public async Task Given_No_Test_Page_A_Test_Is_Refused()
    {
        // Arrange
        var id = await AddAsync(Proxy.Details);
        var test = () => Proxies.TestAsync(id, Ct) as Task;

        // Act & Assert
        await test.Assert.FailsWithAsync(ErrorCode.InvalidRequest);
    }

    private async Task<ProxyTest> TestAsync(Uri address, string? password = null)
    {
        var details = DetailsOf(address) with
        {
            Password = password,
            User = password is null ? null : Proxy.User
        };

        var id = await AddAsync(details);
        SetTestPage();

        return await Proxies.TestAsync(id, Ct);
    }
}
