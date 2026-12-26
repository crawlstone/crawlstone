using Crawlstone.Engine.Features.Proxies;
using Crawlstone.Engine.Features.Proxies.Health;
using Crawlstone.Proxies.Formats;
using Crawlstone.Proxies.ValueObjects;
using Crawlstone.Tests.Features.Proxies.Pages.Support;

namespace Crawlstone.Tests.Features.Proxies.Pages;

public class ProxyWordsTests : ProxyPageTestBase
{
    [Fact]
    public void Given_A_Test_That_Could_Not_Tell_The_Proxy_Is_Still_Not_Tested()
    {
        // Arrange
        var check = new ProxyCheck(Clock.GetUtcNow(), null, "The test page is away", TimeSpan.Zero);

        // Act
        var status = ProxyWords.StatusOf(Proxy(1, new ProxyHealth(Guid.Empty) { LastCheck = check }));

        // Assert
        status.Should().Be(ProxyStatus.NotTested);
    }

    [Fact]
    public void Given_A_Failure_Without_A_Rest_The_Proxy_Is_Failing()
    {
        // Act
        var status = ProxyWords.StatusOf(Proxy(1, new ProxyHealth(Guid.Empty) { Failures = 1, FailuresInARow = 1 }));

        // Assert
        status.Should().Be(ProxyStatus.Failing);
    }

    [Fact]
    public void Given_Hours_Older_Than_A_Day_The_Proxy_Was_Not_Used()
    {
        // Arrange
        var health = new ProxyHealth(Guid.Empty) { Hours = [new ProxyHour(Clock.GetUtcNow().AddHours(-25), 3, 0)] };

        // Act
        var lastDay = ProxyWords.LastDayOf(health, Clock.GetUtcNow());

        // Assert
        lastDay.Should().Be("Not used");
    }
}
