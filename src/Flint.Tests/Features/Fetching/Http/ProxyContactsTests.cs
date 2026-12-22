using System.Net;
using Flint.Features.Fetching;
using Flint.Features.Fetching.Http;
using Flint.Infrastructure.Errors;
using Flint.Tests.Features.Fetching.Support;
using Flint.Tests.Testing.Site;
using Microsoft.Extensions.Time.Testing;

namespace Flint.Tests.Features.Fetching.Http;

public class ProxyContactsTests : NetworkTestBase
{
    private readonly FakeTimeProvider _time = new();

    [Theory]
    [InlineData("", 119, ProxyFault.Suspect)]
    [InlineData("", 120, ProxyFault.Unreachable)]
    [InlineData("http://test.example/", 119, ProxyFault.Suspect)]
    [InlineData("http://test.example/", 120, ProxyFault.Suspect)]
    public async Task Given_A_Proxy_That_Breaks_Off_It_Failed_After_Two_Minutes_And_Only_Without_A_Test_Page(
        string testPage, int seconds, ProxyFault expected)
    {
        // Arrange
        ProxyOptions.Value.TestUrl = testPage;
        await using var proxy = new TestProxy();
        var network = NetworkBehind(systemProxy: null, new NetworkClock(_time));
        var egress = Egress.Through(EgressProxies.At(proxy.Address));
        var site = new DnsEndPoint(Site.NewHost().Name, Site.Port);
        await using var tunnel = await network.DialAsync(site, egress, Ct);

        // Act
        proxy.HangsUp = true;
        _time.Advance(TimeSpan.FromSeconds(seconds));
        var failure = await Record.ExceptionAsync(() => network.DialAsync(site, egress, Ct));

        // Assert
        NetworkFailures.FaultOf((FlintException)failure!).Should().Be(expected);
    }
}
