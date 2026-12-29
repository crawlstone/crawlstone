using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Robots;
using Crawlstone.Engine.Tests.Fetch.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Fetch.Robots;

public class SiteRobotsTests(FetchingFixture fixture) : FetchingTestBase(fixture)
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_Job_Behind_A_Proxy_It_Heeds_The_File_Its_First_Page_Left_Behind(bool skipTls)
    {
        // Arrange
        var url = Site.NewHost().Robots("User-agent: *\nCrawl-delay: 7").Url("/");
        var access = new RobotsAccess(Egress.Direct, skipTls);
        var options = new RequestOptions
        {
            Proxy = ProxyUse.Always,
            SkipTlsVerification = skipTls
        };

        await Host.Services.GetRequiredService<RobotsPolicy>().CheckAsync(url, access, Ct);

        // Act
        var delay = await Host.Services.GetRequiredService<SiteRobots>().FindDelayAsync(url, options, Ct);

        // Assert
        delay.Should().Be(TimeSpan.FromSeconds(7));
    }
}
