using System.Net;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Fetching.Http;
using Crawlstone.Engine.Features.Proxies.Checking;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Features.Fetching.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Features.Fetching.Http;

public class ProxyContactsTests : NetworkTestBase
{
    private const string TestPage = "http://test.example/";

    private readonly FakeTimeProvider _time = new();

    protected override TimeProvider TestabilityClock => _time;

    [Theory]
    [InlineData("", 119, ProxyFault.Suspect)]
    [InlineData("", 120, ProxyFault.Unreachable)]
    [InlineData(TestPage, 119, ProxyFault.Suspect)]
    [InlineData(TestPage, 120, ProxyFault.Suspect)]
    public async Task Given_A_Proxy_That_Breaks_Off_It_Failed_After_Two_Minutes_And_Only_Without_A_Test_Page(
        string testPage, int seconds, ProxyFault expected)
    {
        // Arrange
        ProxyOptions.Value.TestUrl = testPage;

        // Act
        var fault = await BreakOffAfterAsync(seconds);

        // Assert
        fault.Should().Be(expected);
    }

    [Theory]
    [InlineData(TestPage, 119, ProxyFault.Suspect)]
    [InlineData(TestPage, 120, ProxyFault.Unreachable)]
    [InlineData("http://other.example/", 120, ProxyFault.Suspect)]
    public async Task Given_A_Test_That_Could_Not_Tell_A_Proxy_That_Breaks_Off_Failed_Until_The_Test_Page_Is_Another(
        string testPage, int seconds, ProxyFault expected)
    {
        // Arrange
        ProxyOptions.Value.TestUrl = testPage;
        Testability.Note(Guid.Empty, new Uri(TestPage), ProxyTestOutcome.Unknown);

        // Act
        var fault = await BreakOffAfterAsync(seconds);

        // Assert
        fault.Should().Be(expected);
    }

    // What a tunnel ends with that the proxy breaks off, so long after one that it opened
    private async Task<ProxyFault?> BreakOffAfterAsync(int seconds)
    {
        await using var proxy = new TestProxy();
        var network = NetworkBehind(systemProxy: null, new NetworkClock(_time));
        var egress = Egress.Through(EgressProxies.At(proxy.Address));
        var site = new DnsEndPoint(Site.NewHost().Name, Site.Port);
        await using var tunnel = await network.DialAsync(site, egress, Ct);

        proxy.HangsUp = true;
        _time.Advance(TimeSpan.FromSeconds(seconds));
        var failure = await Record.ExceptionAsync(() => network.DialAsync(site, egress, Ct));

        return NetworkFailures.FaultOf((CrawlstoneException)failure!);
    }
}
