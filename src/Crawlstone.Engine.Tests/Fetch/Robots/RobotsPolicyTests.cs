using Crawlstone.Engine.Fetch.Http;
using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Robots;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Options;
using Crawlstone.Engine.Tests.Testing.Security;
using Crawlstone.Engine.Tests.Testing.Site;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Fetch.Robots;

public class RobotsPolicyTests(FetchingFixture fixture) : FetchingTestBase(fixture)
{
    private const string Everything = "User-agent: *\nDisallow: /";

    public static TheoryData<string> Refused => RefusedHosts.All;

    [Fact]
    public async Task Given_A_Disallowed_Page_It_Is_Not_Asked_For()
    {
        // Arrange
        var host = Site.NewHost()
            .Robots("User-agent: *\nDisallow: /private")
            .Answer("/private", SiteAnswers.Html(Pages.Page));

        // Act
        var error = await Fetching(PageAt(host.Url("/private"))).Assert.FailsWithAsync(ErrorCode.RobotsDenied);

        // Assert
        host.Paths.Should().Equal("/robots.txt");
        error.Message.Should().Be($"The robots.txt of {host.Name} asks CrawlstoneBot not to fetch this page");
    }

    [Fact]
    public async Task Given_A_Redirect_To_Another_Host_Its_Robots_Txt_Decides()
    {
        // Arrange
        var end = Site.NewHost().Robots(Everything).Answer("/end", SiteAnswers.Html(Pages.Page));
        var start = Site.NewHost().Answer("/", SiteAnswers.Redirect(end.Url("/end")));

        // Act
        await Fetching(PageAt(start.Url("/"))).Assert.FailsWithAsync(ErrorCode.RobotsDenied);

        // Assert
        end.Paths.Should().Equal("/robots.txt");
    }

    [Fact]
    public async Task Given_A_Refresh_To_Another_Host_Its_Robots_Txt_Decides()
    {
        // Arrange
        var end = Site.NewHost().Robots(Everything);
        var start = Site.NewHost()
            .Answer("/", SiteAnswers.Html($"<meta http-equiv=refresh content='0;url={end.Url("/end")}'>"));

        // Act
        await Fetching(PageAt(start.Url("/"))).Assert.FailsWithAsync(ErrorCode.RobotsDenied);

        // Assert
        end.Paths.Should().Equal("/robots.txt");
    }

    [Theory]
    [InlineData(400)]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(404)]
    [InlineData(410)]
    public async Task Given_A_Robots_Txt_The_Site_Does_Not_Have_Everything_Is_Allowed(int status)
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html(Pages.Page))
            .Answer("/robots.txt", SiteAnswers.Text(Everything, status: status));

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/")), Ct);

        // Assert
        outcome.Page.StatusCode.Should().Be(200);
    }

    [Theory]
    [InlineData(429)]
    [InlineData(500)]
    [InlineData(503)]
    public async Task Given_A_Robots_Txt_The_Site_Fails_To_Send_Nothing_Is_Allowed(int status)
    {
        // Arrange
        var host = Site.NewHost().Answer("/robots.txt", SiteAnswers.Status(status));

        // Act
        var error = await Fetching(PageAt(host.Url("/"))).Assert.FailsWithAsync(ErrorCode.RobotsDenied);

        // Assert
        host.Paths.Should().Equal("/robots.txt");
        error.Message.Should().StartWith(
            $"The site refused Crawlstone's request for its robots.txt with HTTP {status}.");
    }

    [Fact]
    public async Task Given_A_Connection_That_Breaks_On_Robots_Txt_Nothing_Is_Allowed()
    {
        // Arrange
        var host = Site.NewHost().Answer("/robots.txt", SiteAnswers.Reset());

        // Act
        var error = await Fetching(PageAt(host.Url("/"))).Assert.FailsWithAsync(ErrorCode.RobotsDenied);

        // Assert
        host.Paths.Should().NotContain("/");
        error.Message.Should().StartWith("robots.txt could not be read");
    }

    [Fact]
    public async Task Given_A_Robots_Txt_Behind_A_Redirect_It_Is_Read_There()
    {
        // Arrange
        var other = Site.NewHost().Answer("/rules.txt", SiteAnswers.Text(Everything));
        var host = Site.NewHost().Answer("/robots.txt", SiteAnswers.Redirect(other.Url("/rules.txt")));

        // Act
        await Fetching(PageAt(host.Url("/"))).Assert.FailsWithAsync(ErrorCode.RobotsDenied);

        // Assert
        other.Paths.Should().Equal("/rules.txt");
    }

    [Fact]
    public async Task Given_A_Huge_Robots_Txt_Its_Beginning_Counts()
    {
        // Arrange
        var filler = string.Concat(Enumerable.Repeat("# nothing to see here\n", 40_000));
        var host = Site.NewHost().Robots($"User-agent: *\nDisallow: /early\n{filler}Disallow: /late\n");

        // Act
        var early = await CheckAsync(host.Url("/early"));
        var late = await CheckAsync(host.Url("/late"));

        // Assert
        late.IsAllowed.Should().BeTrue();
        early.IsAllowed.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Robots_Txt_With_A_Nul_Character_Its_Rules_Are_Kept()
    {
        // Arrange
        var host = Site.NewHost().Robots("User-agent: *\n\0Disallow: /a\nDisallow: /b\0");

        // Act
        var verdict = await CheckAsync(host.Url("/a"));

        // Assert
        verdict.IsAllowed.Should().BeFalse();
    }

    [Fact]
    public async Task Given_Many_Pages_At_Once_Robots_Txt_Is_Asked_For_Once()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var fetches = Enumerable
            .Range(0, 20)
            .Select(number => Fetcher.FetchAsync(PageAt(host.Url($"/?n={number}")), Ct));

        // Act
        await Task.WhenAll(fetches);

        // Assert
        host.Paths.Count(path => path == "/robots.txt").Should().Be(1);
    }

    [Theory]
    [InlineData(404, 23 * 60, 1)]
    [InlineData(404, 25 * 60, 2)]
    [InlineData(503, 9, 1)]
    [InlineData(503, 11, 2)]
    public async Task Given_An_Answer_It_Is_Kept_A_Day_And_A_Failure_Ten_Minutes(int status, int minutes, int asked)
    {
        // Arrange
        var host = Site.NewHost().Answer("/robots.txt", SiteAnswers.Status(status));
        await CheckAsync(host.Url("/"));

        // Act
        Fixture.Clock.Advance(TimeSpan.FromMinutes(minutes));
        await CheckAsync(host.Url("/"));

        // Assert
        host.Paths.Should().HaveCount(asked);
    }

    [Fact]
    public async Task Given_A_Crawl_Delay_It_Reaches_The_Gate()
    {
        // Arrange
        var host = Site.NewHost()
            .Robots("User-agent: *\nCrawl-delay: 0.5")
            .Answer("/", SiteAnswers.Html(Pages.Page));

        // Act
        await Fetcher.FetchAsync(PageAt(host.Url("/?n=1")), Ct);
        await Fetcher.FetchAsync(PageAt(host.Url("/?n=2")), Ct);
        var visits = host.Requests.Where(request => request.Path != "/robots.txt").ToList();
        var apart = TimeProvider.System.GetElapsedTime(visits[0].At, visits[1].At);

        // Assert
        apart.Should().BeGreaterThan(TimeSpan.FromMilliseconds(450));
    }

    [Fact]
    public async Task Given_Robots_Switched_Off_The_File_Is_Not_Even_Asked_For()
    {
        // Arrange
        var host = Site.NewHost().Robots(Everything);
        var options = new FixedOptions<FetchingOptions>(new FetchingOptions
        {
            RespectRobots = false
        });

        var policy = ActivatorUtilities.CreateInstance<RobotsPolicy>(Host.Services, options);

        // Act
        var verdict = await policy.CheckAsync(host.Url("/"), new RobotsAccess(Egress.Direct, SkipTls: false), Ct);

        // Assert
        host.Requests.Should().BeEmpty();
        verdict.IsAllowed.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Sitemap_Robots_Txt_Is_Left_Alone()
    {
        // Arrange
        var host = Site.NewHost()
            .Robots(Everything)
            .Answer("/sitemap.xml.gz", SiteAnswers.Bytes([31, 139], "application/gzip"));

        var request = PageAt(host.Url("/sitemap.xml.gz")) with
        {
            Purpose = FetchPurpose.Sitemap
        };

        // Act
        var outcome = await Fetcher.FetchAsync(request, Ct);

        // Assert
        outcome.Page.Body.Should().HaveCount(2);
        host.Paths.Should().Equal("/sitemap.xml.gz");
    }

    [Fact]
    public async Task Given_An_Untrusted_Site_Its_Failed_Answer_Does_Not_Bind_A_Caller_That_Skips_The_Check()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        await Fetching(PageAt(host.SecureUrl("/"))).Assert.FailsWithAsync(ErrorCode.TlsFailed);
        var request = PageAt(host.SecureUrl("/")) with
        {
            SkipTls = true
        };

        // Act
        var outcome = await Fetcher.FetchAsync(request, Ct);

        // Assert
        outcome.Page.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task Given_A_Site_That_Is_Down_The_Caller_Learns_That_And_Nothing_Of_Robots_Txt()
    {
        // Arrange
        var url = new Uri($"http://{Site.NewHost().Name}:{DeadPorts.Next()}/");

        // Act
        var error = await Fetching(PageAt(url)).Assert.FailsWithAsync(ErrorCode.ConnectionFailed);

        // Assert
        error.Message.Should().StartWith("The host ");
        error.Message.Should().NotContain("robots");
    }

    [Fact]
    public async Task Given_A_Site_That_Accepts_No_Connection_The_Caller_Learns_That_Too()
    {
        // Arrange
        using var full = new FullListener();
        var url = new Uri($"http://{Site.NewHost().Name}:{full.Port}/");

        // Act
        var error = await Fetching(PageAt(url)).Assert.FailsWithAsync(ErrorCode.ConnectionFailed);

        // Assert
        error.Message.Should().NotContain("robots");
    }

    [Fact]
    public async Task Given_A_Robots_Txt_On_A_Host_That_Is_Down_Nothing_Is_Allowed()
    {
        // Arrange
        var other = $"http://{Site.NewHost().Name}:{DeadPorts.Next()}/robots.txt";
        var host = Site.NewHost().Answer("/robots.txt", SiteAnswers.Redirect(other));

        // Act & Assert
        await Fetching(PageAt(host.Url("/"))).Assert.FailsWithAsync(ErrorCode.RobotsDenied);
    }

    [Theory]
    [MemberData(nameof(Refused))]
    public async Task Given_A_Robots_Txt_That_Redirects_To_A_Refused_Host_Nothing_Is_Allowed(string refused)
    {
        // Arrange
        var target = new Uri($"http://{refused}:{Site.Port}/rules");
        var host = Site.NewHost().Answer("/robots.txt", SiteAnswers.Redirect(target));

        // Act
        await Fetching(PageAt(host.Url("/"))).Assert.FailsWithAsync(ErrorCode.RobotsDenied);

        // Assert
        host.Paths.Should().Equal("/robots.txt");
        Site.Requests.Should().NotContain(request => request.Path == "/rules");
    }

    [Fact]
    public async Task Given_An_Unverified_Answer_Over_Http_It_Does_Not_Bind_A_Caller_That_Checks()
    {
        // Arrange
        var rules = Site.NewHost().Robots(Everything);
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html(Pages.Page))
            .Answer("/robots.txt", SiteAnswers.InTurn(
                SiteAnswers.Redirect(rules.SecureUrl("/robots.txt")),
                SiteAnswers.Status(404)));

        var trusting = PageAt(host.Url("/")) with
        {
            SkipTls = true
        };

        await Fetching(trusting).Assert.FailsWithAsync(ErrorCode.RobotsDenied);

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/")), Ct);

        // Assert
        outcome.Page.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task Given_A_File_Read_Before_The_Next_Page_Needs_No_Store()
    {
        // Arrange
        var host = Site.NewHost().Robots(Everything);
        await CheckAsync(host.Url("/a"));
        await WipeAsync<RobotsEntry>();

        // Act
        var verdict = await CheckAsync(host.Url("/b"));

        // Assert
        host.Paths.Should().Equal("/robots.txt");
        verdict.IsAllowed.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Failure_Without_A_Proxy_A_Proxy_Asks_Again()
    {
        // Arrange
        await using var proxy = new TestProxy();
        var host = Site.NewHost().Answer("/robots.txt", SiteAnswers.InTurn(
            SiteAnswers.Status(503),
            SiteAnswers.Status(404)));

        await CheckAsync(host.Url("/"));

        // Act
        var verdict = await CheckAsync(host.Url("/"), Through(proxy.Address));

        // Assert
        verdict.IsAllowed.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Failure_Through_A_Proxy_The_Next_Fetch_Asks_Again()
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            RefuseWith = 500
        };

        var host = Site.NewHost();
        var refused = await CheckAsync(host.Url("/"), Through(proxy.Address));

        // Act
        var verdict = await CheckAsync(host.Url("/"));

        // Assert
        verdict.IsAllowed.Should().BeTrue();
        refused.IsAllowed.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_407_Of_The_Site_Through_A_Proxy_It_Has_No_Robots_Txt()
    {
        // Arrange
        await using var proxy = new TestProxy();
        var host = Site.NewHost().Answer("/robots.txt", SiteAnswers.Status(407));

        // Act
        var verdict = await CheckAsync(host.Url("/"), Through(proxy.Address));

        // Assert
        verdict.IsAllowed.Should().BeTrue();
    }

    [Theory]
    [InlineData(TestProxy.Silence)]
    [InlineData(TestProxy.HangUp)]
    [InlineData(429)]
    public async Task Given_A_407_Of_A_Proxy_That_Can_Not_Be_Asked_It_Is_No_Robots_Txt(int way)
    {
        // Arrange
        await using var proxy = new TestProxy("crawlstone", Pages.Secret)
        {
            LeavesQuestionsWith = way
        };

        var host = Site.NewHost().Robots(Everything);
        var egress = Egress.Through(EgressProxies.At(proxy.Address, "crawlstone", Pages.Secret));

        // Act
        var failure = await Record.ExceptionAsync(() => CheckAsync(host.Url("/"), egress));
        var verdict = await CheckAsync(host.Url("/"));

        // Assert
        verdict.IsAllowed.Should().BeFalse();
        NetworkFailures.IsLikelyOfProxy((CrawlstoneException)failure!).Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Robots_Txt_Read_Through_A_Proxy_The_Next_Fetch_Knows_It()
    {
        // Arrange
        await using var proxy = new TestProxy();
        var host = Site.NewHost().Robots(Everything);
        await CheckAsync(host.Url("/"), Through(proxy.Address));

        // Act
        var verdict = await CheckAsync(host.Url("/"));

        // Assert
        verdict.IsAllowed.Should().BeFalse();
        host.Paths.Should().Equal("/robots.txt");
    }

    [Theory]
    [InlineData(402)]
    [InlineData(403)]
    [InlineData(451)]
    public async Task Given_A_Refusal_That_A_Proxy_Carried_The_Rules_Of_The_Site_Still_Count(int status)
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            RefuseWith = status
        };

        var host = Site.NewHost().Robots(Everything);
        await CheckAsync(host.Url("/"), Through(proxy.Address));

        // Act
        var verdict = await CheckAsync(host.Url("/"));

        // Assert
        verdict.IsAllowed.Should().BeFalse();
    }

    // As when a proxy sends everybody to a page of its own that asks for money
    [Fact]
    public async Task Given_A_Carried_Redirect_To_A_Refusal_The_Rules_Of_The_Site_Still_Count()
    {
        // Arrange
        await using var proxy = new TestProxy();
        var refusal = Site.NewHost().Answer("/", SiteAnswers.Status(402));
        var host = Site.NewHost().Answer("/robots.txt", SiteAnswers.InTurn(
            SiteAnswers.Redirect(refusal.SecureUrl("/")),
            SiteAnswers.Text(Everything)));

        await CheckAsync(host.Url("/"), Through(proxy.Address), skipTls: true);

        // Act
        var verdict = await CheckAsync(host.Url("/"), skipTls: true);

        // Assert
        verdict.IsAllowed.Should().BeFalse();
    }

    [Theory]
    [InlineData(404)]
    [InlineData(410)]
    public async Task Given_No_Robots_Txt_Behind_A_Proxy_The_Next_Fetch_Knows_It(int status)
    {
        // Arrange
        await using var proxy = new TestProxy();
        var host = Site.NewHost().Answer("/robots.txt", SiteAnswers.Status(status));
        await CheckAsync(host.Url("/"), Through(proxy.Address));

        // Act
        await CheckAsync(host.Url("/"));

        // Assert
        host.Paths.Should().Equal("/robots.txt");
    }

    [Fact]
    public async Task Given_A_Refusal_Through_A_Tunnel_The_Next_Fetch_Knows_It()
    {
        // Arrange
        await using var proxy = new TestProxy();
        var host = Site.NewHost().Answer("/robots.txt", SiteAnswers.Status(403));
        await CheckAsync(host.SecureUrl("/"), Through(proxy.Address), skipTls: true);

        // Act
        await CheckAsync(host.SecureUrl("/"), skipTls: true);

        // Assert
        host.Paths.Should().Equal("/robots.txt");
    }

    [Theory]
    [InlineData(59, 1)]
    [InlineData(61, 2)]
    public async Task Given_A_Refusal_That_A_Proxy_Carried_It_Asks_Again_After_A_Minute(int seconds, int asked)
    {
        // Arrange
        await using var proxy = new TestProxy();
        var host = Site.NewHost().Answer("/robots.txt", SiteAnswers.Status(403));
        await CheckAsync(host.Url("/"), Through(proxy.Address));

        // Act
        Fixture.Clock.Advance(TimeSpan.FromSeconds(seconds));
        await CheckAsync(host.Url("/"), Through(proxy.Address));

        // Assert
        host.Paths.Should().HaveCount(asked);
    }

    // A seller may have one address for all its customers
    [Fact]
    public async Task Given_A_Refusal_For_One_User_Of_A_Proxy_Address_Another_One_Asks_Again()
    {
        // Arrange
        await using var proxy = new TestProxy();
        var host = Site.NewHost().Answer("/robots.txt", SiteAnswers.Status(403));
        await CheckAsync(host.Url("/"), Egress.Through(EgressProxies.At(proxy.Address, "anna", Pages.Secret)));

        // Act
        await CheckAsync(host.Url("/"), Egress.Through(EgressProxies.At(proxy.Address, "berta", Pages.Secret)));

        // Assert
        host.Paths.Should().HaveCount(2);
    }

    [Fact]
    public async Task Given_A_Cache_Full_Of_Sites_The_Refusals_Of_A_Proxy_Are_Still_Kept()
    {
        // Arrange
        await using var proxy = new TestProxy();
        await GivenStoredAsync(Enumerable.Range(0, 500).Select(number => $"http://site{number}.example:80"));

        var first = Site.NewHost().Answer("/robots.txt", SiteAnswers.Status(403));
        var second = Site.NewHost().Answer("/robots.txt", SiteAnswers.Status(403));
        await CheckAsync(first.Url("/"), Through(proxy.Address));
        await CheckAsync(second.Url("/"), Through(proxy.Address));

        // Act
        await CheckAsync(first.Url("/"), Through(proxy.Address));

        // Assert
        first.Paths.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Failure_It_Does_Not_Outlive_A_Restart()
    {
        // Arrange
        var host = Site.NewHost().Answer("/robots.txt", SiteAnswers.InTurn(
            SiteAnswers.Status(503),
            SiteAnswers.Status(404)));

        await CheckAsync(host.Url("/"));
        var restarted = ActivatorUtilities.CreateInstance<RobotsPolicy>(Host.Services);

        // Act
        var verdict = await restarted.CheckAsync(host.Url("/"), new RobotsAccess(Egress.Direct, SkipTls: false), Ct);

        // Assert
        verdict.IsAllowed.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Proxy_That_Does_Not_Answer_The_Caller_Learns_It_Was_The_Proxy()
    {
        // Arrange
        using var full = new FullListener();
        var egress = Through(new Uri($"http://127.0.0.1:{full.Port}"));
        var check = () => CheckAsync(Site.NewHost().Url("/"), egress) as Task;

        // Act
        var error = await check.Assert.FailsWithAsync(ErrorCode.ConnectionFailed);

        // Assert
        error.Message.Should().Be("The proxy did not accept a connection in time");
    }

    [Fact]
    public async Task Given_A_Proxy_That_Fails_On_The_Way_To_A_Moved_Robots_Txt_The_Caller_Learns_It_Was_The_Proxy()
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            TakesOneConnection = true
        };

        var elsewhere = Site.NewHost().SecureUrl("/robots.txt");
        var host = Site.NewHost().Answer("/robots.txt", SiteAnswers.Redirect(elsewhere));
        var check = () => CheckAsync(host.Url("/"), Through(proxy.Address)) as Task;

        // Act
        var error = await check.Assert.FailsWithAsync(ErrorCode.ConnectionFailed);

        // Assert
        error.Message.Should().Be("The proxy refused the connection or can't be reached");
    }

    [Fact]
    public async Task Given_A_Silent_Site_That_Keeps_The_Only_Connection_Its_Proxy_Is_Only_Suspected()
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            TakesOneConnection = true
        };

        var never = new TaskCompletionSource().Task;
        var host = Site.NewHost().Answer("/robots.txt", SiteAnswers.Held(never, SiteAnswers.Status(404)));

        // Act
        var failure = await Record.ExceptionAsync(() => CheckAsync(host.Url("/"), Through(proxy.Address)));

        // Assert
        NetworkFailures.FaultOf((CrawlstoneException)failure!).Should().Be(ProxyFault.Suspect);
    }

    [Fact]
    public async Task Given_A_Proxy_That_Never_Answers_The_Caller_Learns_It_Was_The_Proxy()
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            LeavesQuestionsWith = TestProxy.Silence
        };

        var never = new TaskCompletionSource().Task;
        var host = Site.NewHost().Answer("/robots.txt", SiteAnswers.Held(never, SiteAnswers.Status(404)));
        var check = () => CheckAsync(host.Url("/"), Through(proxy.Address)) as Task;

        // Act
        var error = await check.Assert.FailsWithAsync(ErrorCode.ConnectionFailed);

        // Assert
        error.Message.Should().Be($"The proxy opened no connection to {host.Name}");
    }

    // Read from the database, so that no site has to be asked
    private async Task GivenStoredAsync(IEnumerable<string> origins)
    {
        var expiresAt = Fixture.Clock.GetUtcNow().AddHours(1);
        var entries = origins.Select(origin => new RobotsEntry { Id = origin, ExpiresAt = expiresAt }).ToList();

        await using var session = Host.Services.GetRequiredService<IDocumentStore>().LightweightSession();
        session.Store<RobotsEntry>(entries);
        await session.SaveChangesAsync(Ct);

        foreach (var entry in entries) await CheckAsync(new Uri(entry.Id));
    }

    private static Egress Through(Uri proxy) => Egress.Through(EgressProxies.At(proxy));

    private Task<RobotsVerdict> CheckAsync(Uri url, Egress? egress = null, bool skipTls = false) =>
        Host.Services
            .GetRequiredService<RobotsPolicy>()
            .CheckAsync(url, new RobotsAccess(egress ?? Egress.Direct, skipTls), Ct);
}
