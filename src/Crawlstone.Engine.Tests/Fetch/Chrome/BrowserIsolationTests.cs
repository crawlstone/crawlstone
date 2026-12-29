using System.Net;
using System.Net.Sockets;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Security;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Tests.Fetch.Chrome;

// What a hostile page can try; the site listens on the loopback address, so whatever gets there is seen
public class BrowserIsolationTests : BrowserPoolTestBase
{
    private const string Done = "() => document.title === 'done'";

    private const string CopyAll =
        "() => { document.querySelector('textarea').select(); return document.execCommand('copy'); }";

    private const string EmptyField =
        "() => { const field = document.querySelector('textarea'); field.value = ''; field.focus(); }";

    private static readonly string[] Modifiers =
        ["", "Shift+", "Control+", "ControlOrMeta+", "Alt+", "Meta+", "Control+Shift+", "Shift+Alt+", "Control+Alt+"];

    private static readonly string[] Keys =
        ["v", "V", "KeyV", "Insert", "Numpad0", "c", "x", "y", "z", "b", "p", "NumpadDecimal", "Delete", "v+a"];

    private static IEnumerable<string> Shortcuts =>
        Modifiers.SelectMany(modifier => Keys.Select(key => modifier + key));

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

    [Fact]
    public async Task Given_A_Copied_Text_No_Allowed_Key_Pastes_It()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html("<textarea>copied</textarea>"));
        using var other = await LeaseAsync();
        await OpenAsync(other, host.Url("/"));
        using var lease = await LeaseAsync();
        await OpenAsync(lease, host.Url("/"));
        var page = lease.Context.Pages[0];
        await other.Context.Pages[0].EvaluateAsync(CopyAll).WaitAsync(Ct);
        await page.EvaluateAsync(EmptyField).WaitAsync(Ct);
        var pastedByControlV = await PressAsync(page, "Control+V");

        // Act
        var pasting = new List<string>();

        foreach (var key in Shortcuts.Where(IsAllowed))
        {
            await page.EvaluateAsync(EmptyField).WaitAsync(Ct);
            if ((await PressAsync(page, key)).Contains("copied")) pasting.Add(key);
        }

        // Assert
        pastedByControlV.Should().Be("copied");
        pasting.Should().BeEmpty();
    }

    private static bool IsAllowed(string key) => ActionRules.ProblemOf([new PressAction { Key = key }]) is null;

    private static async Task<string> PressAsync(IPage page, string key)
    {
        await page.Keyboard.PressAsync(key).WaitAsync(Ct);

        return await page.EvaluateAsync<string>("() => document.querySelector('textarea').value").WaitAsync(Ct);
    }

    private static async Task RunAsync(IBrowserContext context, Uri url)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync(url.AbsoluteUri).WaitAsync(Ct);
        await page.WaitForFunctionAsync(Done).WaitAsync(Ct);
    }
}
