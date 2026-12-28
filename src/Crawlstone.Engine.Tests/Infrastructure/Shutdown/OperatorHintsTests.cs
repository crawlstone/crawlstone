using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Engine.Infrastructure.Shutdown;
using Crawlstone.Engine.Tests.Infrastructure.Shutdown.Support;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Infrastructure.Shutdown;

public class OperatorHintsTests : UnitTestBase
{
    private const long Gigabyte = 1024L * 1024 * 1024;

    [Theory]
    [InlineData("Production", null, true)]
    [InlineData("Production", "10.0.1.0/24", false)]
    [InlineData("Development", null, false)]
    public async Task Given_No_Trusted_Proxy_In_Production_A_Warning_Names_The_Setting(
        string environment, string? network, bool isWarned)
    {
        // Arrange
        var log = new MessageRecorder<OperatorHints>();
        var proxies = new TrustedProxyOptions
        {
            TrustedNetworks = network is null ? [] : [network]
        };

        var hosting = new HostingEnvironment
        {
            EnvironmentName = environment
        };

        var hints = new OperatorHints(hosting, Microsoft.Extensions.Options.Options.Create(proxies), log);

        // Act
        await hints.StartAsync(Ct);

        // Assert
        log.Messages.Any(message => message.Contains("Server:TrustedNetworks:0"))
            .Should().Be(isWarned);
    }

    [Theory]
    [InlineData(1.5, true)]
    [InlineData(3, false)]
    public void Given_Less_Than_The_Least_Memory_It_Is_Short(double gigabytes, bool isShort)
    {
        // Act
        var result = OperatorHints.IsShort((long)(gigabytes * Gigabyte));

        // Assert
        result.Should().Be(isShort);
    }
}
