using System.Net;
using System.Net.Sockets;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Tests.Features.Fetching.Support;
using Crawlstone.Engine.Tests.Testing.Security;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Tests.Features.Fetching.Browsing;

// What a hostile page can try; the site listens on the loopback address, so whatever gets there is seen
public class BrowserIsolationTests : BrowserPoolTestBase
{
    private const string Done = "() => document.title === 'done'";

    [Fact]
    public async Task Given_Addresses_Inside_The_Network_No_Part_Of_A_Page_Reaches_Them()
    {
        // Arrange
        var targets = RefusedHosts.All.Select(row => $"{row.Data}:{Site.Port}").ToList();
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(HostilePages.Reaching(targets)));

        using var lease = await LeaseAsync();

        // Act
        await RunAsync(lease.Context, host.Url("/"));
        var missed = targets.Where(target => !lease.HasRefused(HostilePages.AddressOf(target)));

        // Assert
        missed.Should().BeEmpty();
        Site.Requests.Select(request => request.Host).Distinct().Should().Equal(host.Name);
    }

    [Fact]
    public async Task Given_Protocols_That_Are_No_Http_Nothing_Leaves_Chrome()
    {
        // Arrange
        using var overTcp = new TcpListener(IPAddress.Loopback, 0);
        overTcp.Start();
        var port = ((IPEndPoint)overTcp.LocalEndpoint).Port;
        var target = $"127.0.0.1:{port}";
        using var overUdp = new UdpClient(new IPEndPoint(IPAddress.Loopback, port));
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(HostilePages.Whispering(target)));

        var insecure = new BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true
        };

        using var lease = await Pool.LeaseAsync(Egress.Direct, insecure, Ct);

        // Act
        await RunAsync(lease.Context, host.SecureUrl("/"));

        // Assert
        overUdp.Available.Should().Be(0);
        overTcp.Pending().Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Stopped_Gateway_No_Page_Loads()
    {
        // Arrange
        var host = Site.NewHost();
        using var lease = await LeaseAsync();
        await Gateway.StopAsync(Ct);
        var load = () => OpenAsync(lease, host.Url("/"));

        // Act
        await load.Should().ThrowAsync<PlaywrightException>();

        // Assert
        Site.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Context_That_Has_No_Gateway_No_Page_Loads()
    {
        // Arrange
        var host = Site.NewHost();
        using var lease = await LeaseAsync();
        var page = await lease.Chrome.Browser.NewPageAsync();
        var load = () => page.GotoAsync($"http://127.0.0.1:{Site.Port}/");

        // Act
        await load.Should().ThrowAsync<PlaywrightException>();

        // Assert
        Site.Requests.Should().BeEmpty();
    }

    private static async Task RunAsync(IBrowserContext context, Uri url)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync(url.AbsoluteUri).WaitAsync(Ct);
        await page.WaitForFunctionAsync(Done).WaitAsync(Ct);
    }
}
