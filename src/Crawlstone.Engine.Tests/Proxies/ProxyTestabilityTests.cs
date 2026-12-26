using Crawlstone.Engine.Proxies;
using Crawlstone.Engine.Proxies.Checks;
using Crawlstone.Engine.Proxies.Options;
using Crawlstone.Engine.Tests.Testing.Options;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Proxies;

public class ProxyTestabilityTests : UnitTestBase
{
    private static readonly Uri TestPage = new("http://test.example/");

    private readonly FakeTimeProvider _time = new();

    private readonly FixedOptions<ProxiesOptions> _options = new(new ProxiesOptions
    {
        TestUrl = TestPage.AbsoluteUri
    });

    private ProxyTestability Testability => field ??= new ProxyTestability(_options, _time);

    [Theory]
    [InlineData(599, false)]
    [InlineData(600, true)]
    public void Given_A_Test_That_Could_Not_Tell_The_Next_One_May_After_Ten_Minutes(int seconds, bool expected)
    {
        // Arrange
        Testability.Note(Guid.Empty, TestPage, ProxyTestOutcome.Unknown);

        // Act
        _time.Advance(TimeSpan.FromSeconds(seconds));

        // Assert
        Testability.CanTell(Guid.Empty).Should().Be(expected);
    }

    [Fact]
    public void Given_A_Test_That_Told_Before_The_Time_Was_Over_It_Can_Tell_Again()
    {
        // Arrange
        Testability.Note(Guid.Empty, TestPage, ProxyTestOutcome.Unknown);

        // Act
        Testability.Note(Guid.Empty, TestPage, ProxyTestOutcome.Failed);

        // Assert
        Testability.CanTell(Guid.Empty).Should().BeTrue();
    }
}
