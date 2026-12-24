using Crawlstone.Engine.Features.Fetching.Browsing;

namespace Crawlstone.Engine.Tests.Features.Fetching.Browsing;

public class AdHostsTests
{
    [Theory]
    [InlineData("doubleclick.net", true)]
    [InlineData("stats.g.DoubleClick.net", true)]
    [InlineData("cdn.consentmanager.net", true)]
    [InlineData("notdoubleclick.net", false)]
    [InlineData("net", false)]
    [InlineData("shop.test", false)]
    public void A_Host_Is_Known_By_Its_Domain(string host, bool isAd) =>
        AdHosts.Contains(host).Should().Be(isAd);
}
