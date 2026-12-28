using System.Text;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Proxies.Selection;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Site;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Fetch.Ladder;

public class LadderTests(BrowserFixture fixture) : BrowserTestBase(fixture)
{
    private const string Challenge = "<html><head><title>Just a moment...</title></head><body></body></html>";

    // The gateway sends one request of Chrome per connection
    private const string ThroughGateway = "close";

    private IPageFetcher Fetcher => Host.Services.GetRequiredService<IPageFetcher>();

    [Fact]
    public async Task Given_A_Page_Its_Script_Fills_The_Browser_Gets_It()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(App()));

        // Act
        var outcome = await FetchAsync(host.Url("/"));

        // Assert
        outcome.Warnings.Should().BeEmpty();
        outcome.Rung.Should().Be(FetchRung.Browser);
        outcome.Attempts.Select(attempt => attempt.Rung).Should().Equal(FetchRung.Http, FetchRung.Browser);
        outcome.Attempts.Select(attempt => attempt.Outcome).Should().Equal(AttemptOutcome.Empty, AttemptOutcome.Ok);
        TextOf(outcome.Page).Should().Contain(Pages.Notice);
    }

    [Fact]
    public async Task Given_A_Climb_To_The_Browser_It_Is_Counted_With_Its_Reason()
    {
        // Arrange
        using var recorder = new EscalationRecorder();
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html(App()))
            .Answer("/static", SiteAnswers.Html(Pages.Page));

        // Act
        await FetchAsync(host.Url("/static"));
        await FetchAsync(host.Url("/"));

        // Assert
        recorder.Climbs.Should().Equal("http needsscript");
    }

    [Fact]
    public async Task Given_A_Served_Menu_Beside_A_Main_Part_Its_Script_Writes_The_Browser_Gets_It()
    {
        // Arrange
        var menu = string.Concat(Enumerable.Range(1, 30).Select(number => $"<a href=\"/{number}\">Abteilung {number}</a> "));
        var text = $"<h1>{Pages.Title}</h1>{Pages.Article}";
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(
            $"<nav>{menu}</nav><main>Loading...</main><script>"
            + $"setTimeout(() => document.querySelector('main').innerHTML = `{text}`, 1000)</script>"));

        // Act
        var outcome = await FetchAsync(host.Url("/"));

        // Assert
        outcome.HasPage.Should().BeTrue();
        outcome.Rung.Should().Be(FetchRung.Browser);
        TextOf(outcome.Page).Should().Contain($"<main><h1>{Pages.Title}</h1>");
    }

    [Fact]
    public async Task Given_A_Page_Its_Script_Never_Fills_It_Is_No_Success_And_Warns()
    {
        // Arrange
        var page = "<body><div id=\"root\"></div><svg></svg><p>Loading</p><script>setTimeout(() => 1, 60000)</script></body>";
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(page));

        // Act
        var outcome = await FetchAsync(host.Url("/"));

        // Assert
        outcome.HasPage.Should().BeFalse();
        outcome.Rung.Should().Be(FetchRung.Browser);
        outcome.Warnings.Should().Equal(
            "The page still waited for its script when it was read, so its content may be missing.");
    }

    [Fact]
    public async Task Given_A_Refusal_In_A_Frame_The_Browser_S_Page_Is_One_Too()
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html("<iframe src=\"/_Incapsula_Resource\" width=600 height=400></iframe>"))
            .Answer("/_Incapsula_Resource", SiteAnswers.Html("Request unsuccessful. Incapsula incident ID: 877000-123"));

        // Act
        var outcome = await FetchAsync(host.Url("/"));

        // Assert
        TextOf(outcome.Page).Should().Contain("incident ID");
        outcome.HasPage.Should().BeFalse();
        outcome.Warnings.Should().Equal("The site refused automated access.");
    }

    [Fact]
    public async Task Given_A_Consent_Page_Whose_Dialog_Is_Of_Another_Site_The_Warning_Is_About_Consent()
    {
        // Arrange
        var service = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Redirect("/consent/"))
            .Answer("/consent/", SiteAnswers.Html($"<iframe src=\"{service.Url("/")}\" width=600 height=400></iframe>"));

        // Act
        var outcome = await FetchAsync(host.Url("/"));

        // Assert
        outcome.Warnings.Should().Equal("The site showed its consent page instead of the page asked for.");
    }

    [Fact]
    public async Task Given_A_Page_With_Its_Text_In_The_Script_The_Browser_Gets_It_And_The_Host_Is_Not_Remembered()
    {
        // Arrange
        var page = $"<html><body><h1>{Pages.Title}</h1><script>{Pages.Quotes}</script></body></html>";
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(page));

        // Act
        var outcome = await FetchAsync(host.Url("/"));
        var profile = await FindProfileAsync(host);

        // Assert
        profile.Should().BeNull();
        outcome.Rung.Should().Be(FetchRung.Browser);
        TextOf(outcome.Page).Should().Contain("<div class=\"quote\"><span class=\"text\">\u201c");
    }

    [Fact]
    public async Task Given_A_Host_That_Needed_The_Browser_Its_Next_Page_Starts_There()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(App())).Answer("/next", SiteAnswers.Html(App()));

        // Act
        await FetchAsync(host.Url("/"));
        var next = await FetchAsync(host.Url("/next"));
        var profile = await FindProfileAsync(host);

        // Assert
        profile!.Rung.Should().Be(FetchRung.Browser);
        profile.Until.Should().Be(Fixture.Clock.GetUtcNow().AddHours(24));
        next.Attempts.Select(attempt => attempt.Rung).Should().Equal(FetchRung.Browser);
    }

    [Fact]
    public async Task Given_A_Remembered_Host_Every_Twentieth_Page_Starts_Over_And_Forgets_What_Is_Not_Needed()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(App()));
        var profiles = Host.Services.GetRequiredService<HostProfiles>();
        await FetchAsync(host.Url("/"));

        for (var page = 1; page < 20; page++)
        {
            await profiles.FindAsync(host.Url("/"), Ct);
        }

        host.Answer("/", SiteAnswers.Html(Pages.Page));

        // Act
        var outcome = await FetchAsync(host.Url("/"));
        var profile = await FindProfileAsync(host);

        // Assert
        profile.Should().BeNull();
        outcome.Attempts.Select(attempt => attempt.Rung).Should().Equal(FetchRung.Http);
    }

    [Fact]
    public async Task Given_A_Site_That_Refuses_Plain_Requests_The_Browser_Gets_Its_Page()
    {
        // Arrange
        var host = Site.NewHost().Answer(
            "/", SiteAnswers.InTurn(SiteAnswers.Html(Challenge, 403), SiteAnswers.Html(Pages.Page)));

        // Act
        var outcome = await FetchAsync(host.Url("/"));

        // Assert
        outcome.Page.StatusCode.Should().Be(200);
        outcome.Rung.Should().Be(FetchRung.Browser);
        outcome.Attempts[0].Outcome.Should().Be(AttemptOutcome.Blocked);
    }

    [Fact]
    public async Task Given_A_Site_That_Refuses_Both_The_Refusal_Comes_With_A_Warning()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Challenge, 403));

        // Act
        var outcome = await FetchAsync(host.Url("/"));

        // Assert
        outcome.Page.StatusCode.Should().Be(403);
        outcome.Warnings.Should().Equal("The site refused automated access.");
        outcome.Attempts.Select(attempt => attempt.Outcome).Should().Equal(AttemptOutcome.Blocked, AttemptOutcome.Blocked);
    }

    [Theory]
    [InlineData(404, "text/html", "<p>Gone</p>")]
    [InlineData(403, "application/json", "{}")]
    [InlineData(200, "application/json", "")]
    [InlineData(204, null, "")]
    public async Task Given_An_Answer_A_Browser_Can_Not_Change_It_Is_Not_Asked(int status, string? type, string body)
    {
        // Arrange
        var host = Site.NewHost().Answer(
            "/", status == 204 ? SiteAnswers.Status(204) : SiteAnswers.Bytes(Encoding.UTF8.GetBytes(body), type, status));

        // Act
        var outcome = await FetchAsync(host.Url("/"));

        // Assert
        outcome.Page.StatusCode.Should().Be(status);
        outcome.Attempts.Select(attempt => attempt.Rung).Should().Equal(FetchRung.Http);
    }

    [Fact]
    public async Task Given_A_Site_That_Is_Down_No_Browser_Is_Asked()
    {
        // Arrange
        var host = Site.NewHost();
        var url = new Uri($"http://{host.Name}:{DeadPorts.Next()}/");
        var fetch = () => FetchAsync(url) as Task;

        // Act & Assert
        await fetch.Assert.FailsWithAsync(ErrorCode.ConnectionFailed);
    }

    [Fact]
    public async Task Given_A_Site_That_Breaks_Off_Plain_Requests_The_Browser_Is_Tried()
    {
        // Arrange
        var host = Site.NewHost().Answer(
            "/", context => context.Request.Headers.Connection == ThroughGateway
                ? SiteAnswers.Html(Pages.Page)(context)
                : SiteAnswers.Reset()(context));

        // Act
        var outcome = await FetchAsync(host.Url("/"));

        // Assert
        outcome.Rung.Should().Be(FetchRung.Browser);
        outcome.Attempts[0].Outcome.Should().Be(AttemptOutcome.Failed);
    }

    [Fact]
    public async Task Given_A_Site_That_Only_Answers_Browsers_Plain_Requests_Leave_Them_Time()
    {
        // Arrange
        var never = new TaskCompletionSource().Task;
        var host = Site.NewHost().Answer("/", SiteAnswers.InTurn(
            SiteAnswers.Held(never, SiteAnswers.Status(200)), SiteAnswers.Html(Pages.Page)));

        var request = PageAt(host.Url("/")) with
        {
            Timeout = TimeSpan.FromSeconds(8)
        };

        // Act
        var outcome = await Fetcher.FetchAsync(request, Ct);

        // Assert
        outcome.Rung.Should().Be(FetchRung.Browser);
        outcome.Attempts[0].Duration.Should().BeGreaterThanOrEqualTo(request.Timeout * 0.25);
        outcome.Attempts[0].Duration.Should().BeLessThanOrEqualTo(request.Timeout * 0.4 + TimeSpan.FromSeconds(1));
        outcome.Attempts[0].Reason.Should().StartWith("The page did not arrive within ");
    }

    [Fact]
    public async Task Given_No_Time_For_The_Browser_The_Better_Page_So_Far_Comes_Back()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.InTurn(
            SiteAnswers.Html(App()), SiteAnswers.Held(new TaskCompletionSource().Task, SiteAnswers.Status(200))));

        var request = PageAt(host.Url("/")) with
        {
            Timeout = TimeSpan.FromSeconds(4)
        };

        // Act
        var outcome = await Fetcher.FetchAsync(request, Ct);

        // Assert
        outcome.Rung.Should().Be(FetchRung.Http);
        outcome.Page.IsRendered.Should().BeFalse();
        outcome.Attempts[1].Reason.Should().MatchRegex(@"^The page did not arrive within (4|[0-3](\.\d)?) seconds$");
    }

    [Fact]
    public async Task Given_A_File_Behind_A_Page_It_Is_Read_With_The_Cookies_Of_The_Page()
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html(
                "<div id=app></div><script>document.cookie = 'pass=1'; location = '/file'</script>"))
            .Answer("/file", context => context.Request.Cookies.ContainsKey("pass")
                ? SiteAnswers.Bytes(Encoding.UTF8.GetBytes(Pages.Secret), "application/octet-stream")(context)
                : SiteAnswers.Status(401)(context));

        // Act
        var outcome = await FetchAsync(host.Url("/"));

        // Assert
        TextOf(outcome.Page).Should().Be(Pages.Secret);
        outcome.Page.FinalUrl.Should().Be(host.Url("/file"));
        outcome.Page.RequestedUrl.Should().Be(host.Url("/"));
        outcome.Attempts.Select(attempt => attempt.Rung).Should().Equal(FetchRung.Http, FetchRung.Browser, FetchRung.Http);
    }

    [Theory]
    [InlineData("application/pdf")]
    [InlineData("application/pdf; charset=binary")]
    [InlineData(null)]
    public async Task Given_A_Pdf_On_A_Host_That_Needs_The_Browser_It_Is_Read_Over_Http(string? contentType)
    {
        // Arrange
        var pdf = $"%PDF-1.7\n% {Pages.Secret}\n%%EOF\n";
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html(App()))
            .Answer("/file", SiteAnswers.Bytes(Encoding.UTF8.GetBytes(pdf), contentType));

        await FetchAsync(host.Url("/"));

        // Act
        var outcome = await FetchAsync(host.Url("/file"));

        // Assert
        outcome.HasPage.Should().BeTrue();
        TextOf(outcome.Page).Should().Be(pdf);
        outcome.Attempts.Select(attempt => attempt.Rung).Should().Equal(FetchRung.Browser, FetchRung.Http);
    }

    [Fact]
    public async Task Given_A_Script_That_Leads_To_A_Pdf_Its_Cookies_Open_It()
    {
        // Arrange
        var pdf = $"%PDF-1.7\n% {Pages.Secret}\n%%EOF\n";
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html(
                "<div id=app></div><script>document.cookie = 'pass=1'; location = '/file'</script>"))
            .Answer("/file", context => context.Request.Cookies.ContainsKey("pass")
                ? SiteAnswers.Bytes(Encoding.UTF8.GetBytes(pdf), "application/pdf")(context)
                : SiteAnswers.Status(401)(context));

        // Act
        var outcome = await FetchAsync(host.Url("/"));

        // Assert
        TextOf(outcome.Page).Should().Be(pdf);
        outcome.Page.FinalUrl.Should().Be(host.Url("/file"));
    }

    [Fact]
    public async Task Given_A_Screenshot_The_Browser_Is_The_First_And_Only_Rung()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var request = PageAt(host.Url("/"), needs => needs with
        {
            Screenshot = new ScreenshotSpec(false, null, ImageFormat.Png, null)
        });

        // Act
        var outcome = await Fetcher.FetchAsync(request, Ct);
        var profile = await FindProfileAsync(host);

        // Assert
        profile.Should().BeNull();
        outcome.Page.Screenshot.Should().NotBeNull();
        outcome.Attempts.Select(attempt => attempt.Rung).Should().Equal(FetchRung.Browser);
    }

    [Fact]
    public async Task Given_A_Site_That_Refuses_This_Machine_A_Proxy_Gets_Its_Page_And_Is_Remembered()
    {
        // Arrange
        await using var proxy = new TestSocksProxy();
        var refusal = SiteAnswers.Html(Challenge, 403);
        var host = Site.NewHost().Answer("/", SiteAnswers.InTurn(refusal, refusal, SiteAnswers.Html(Pages.Page)));
        Proxies.Add(host.Name, proxy.Address);

        // Act
        var outcome = await FetchAsync(host.Url("/"));
        var profile = await FindProfileAsync(host);

        // Assert
        outcome.Page.StatusCode.Should().Be(200);
        proxy.Targets.Should().Contain($"{host.Name}:{host.Url("/").Port}");
        profile!.Rung.Should().Be(FetchRung.ProxyBrowser);
        outcome.Attempts.Select(attempt => attempt.Rung)
            .Should().Equal(FetchRung.Http, FetchRung.Browser, FetchRung.ProxyBrowser);
    }

    [Fact]
    public async Task Given_A_Proxy_That_Does_Not_Connect_The_Next_One_Is_Taken()
    {
        // Arrange
        const byte refused = 2;
        await using var good = new TestSocksProxy();
        await using var bad = new TestSocksProxy();
        bad.Answer = refused;
        var refusal = SiteAnswers.Html(Challenge, 403);
        var host = Site.NewHost().Answer("/", SiteAnswers.InTurn(refusal, refusal, SiteAnswers.Html(Pages.Page)));
        Proxies.Add(host.Name, bad.Address, good.Address);

        // Act
        var outcome = await FetchAsync(host.Url("/"));

        // Assert
        bad.Targets.Should().NotBeEmpty();
        good.Targets.Should().NotBeEmpty();
        outcome.Attempts.Select(attempt => attempt.Rung)
            .Should().Equal(FetchRung.Http, FetchRung.Browser, FetchRung.ProxyBrowser, FetchRung.ProxyBrowser);
    }

    [Fact]
    public async Task Given_A_Request_That_Wants_A_Proxy_Nothing_Reaches_The_Site_Without_One()
    {
        // Arrange
        await using var proxy = new TestSocksProxy();
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        Proxies.Add(host.Name, proxy.Address);

        // Act
        var outcome = await Fetcher.FetchAsync(Proxied(host.Url("/")), Ct);

        // Assert
        outcome.Rung.Should().Be(FetchRung.ProxyHttp);
        host.Paths.Should().Equal("/robots.txt", "/");
        proxy.Targets.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Given_A_Request_That_Wants_A_Proxy_And_A_Dead_One_Robots_Txt_Is_Read_Through_The_Next()
    {
        // Arrange
        await using var good = new TestSocksProxy();
        var dead = new Uri($"socks5://127.0.0.1:{DeadPorts.Next()}");
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        Proxies.Add(host.Name, dead, good.Address);

        // Act
        var outcome = await Fetcher.FetchAsync(Proxied(host.Url("/")), Ct);

        // Assert
        outcome.Page.StatusCode.Should().Be(200);
        good.Targets.Should().NotBeEmpty();
        outcome.Attempts.Select(attempt => attempt.Rung).Should().Equal(FetchRung.ProxyHttp, FetchRung.ProxyHttp);
    }

    [Fact]
    public async Task Given_A_Request_That_Wants_A_Proxy_And_Only_A_Dead_One_It_Fails_As_Unreachable()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        Proxies.Add(host.Name, new Uri($"socks5://127.0.0.1:{DeadPorts.Next()}"));
        var fetch = () => Fetcher.FetchAsync(Proxied(host.Url("/")), Ct) as Task;

        // Act & Assert
        await fetch.Assert.FailsWithAsync(ErrorCode.ConnectionFailed);
        host.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Refusal_By_Robots_Txt_After_A_Dead_Proxy_It_Carries_That_Attempt()
    {
        // Arrange
        await using var good = new TestSocksProxy();
        var host = Site.NewHost().Robots("User-agent: *\nDisallow: /");
        Proxies.Add(host.Name, new Uri($"socks5://127.0.0.1:{DeadPorts.Next()}"), good.Address);

        // Act
        var failure = await Record.ExceptionAsync(() => Fetcher.FetchAsync(Proxied(host.Url("/")), Ct));

        // Assert
        var refusal = (FetchException)failure!;
        refusal.Error.Code.Should().Be(ErrorCode.RobotsDenied);
        refusal.Attempts.Select(attempt => attempt.Rung).Should().Equal(FetchRung.ProxyHttp);
    }

    [Fact]
    public async Task Given_No_Time_Left_After_A_Dead_Proxy_The_Timeout_Carries_That_Attempt()
    {
        // Arrange
        await using var good = new TestSocksProxy();
        var never = new TaskCompletionSource().Task;
        var host = Site.NewHost().Answer("/robots.txt", SiteAnswers.Held(never, SiteAnswers.Status(404)));
        Proxies.Add(host.Name, new Uri($"socks5://127.0.0.1:{DeadPorts.Next()}"), good.Address);
        var request = Proxied(host.Url("/")) with
        {
            Timeout = LadderPlanner.LeastTime + Timeouts.ShortFetch
        };

        // Act
        var failure = await Record.ExceptionAsync(() => Fetcher.FetchAsync(request, Ct));

        // Assert
        var timeout = (FetchException)failure!;
        timeout.Error.Code.Should().Be(ErrorCode.Timeout);
        timeout.Attempts.Select(attempt => attempt.Rung).Should().Equal(FetchRung.ProxyHttp);
    }

    [Fact]
    public async Task Given_A_Request_That_Wants_A_Proxy_And_None_It_Is_Invalid()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var fetch = () => Fetcher.FetchAsync(Proxied(host.Url("/")), Ct) as Task;

        // Act & Assert
        await fetch.Assert.FailsWithAsync(ErrorCode.InvalidRequest);
        host.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Single_Proxy_And_A_Page_Its_Script_Fills_The_Browser_Takes_The_Same_Proxy()
    {
        // Arrange
        await using var proxy = new TestSocksProxy();
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(App()));
        Proxies.Add(host.Name, proxy.Address);

        // Act
        var outcome = await Fetcher.FetchAsync(Proxied(host.Url("/")), Ct);

        // Assert
        TextOf(outcome.Page).Should().Contain(Pages.Notice);
        outcome.Attempts.Select(attempt => attempt.Rung).Should().Equal(FetchRung.ProxyHttp, FetchRung.ProxyBrowser);
    }

    [Fact]
    public async Task Given_A_Single_Proxy_And_A_File_Behind_A_Page_The_File_Is_Read_Through_It()
    {
        // Arrange
        await using var proxy = new TestSocksProxy();
        var host = Site.NewHost().Answer(
            "/", SiteAnswers.Bytes(Encoding.UTF8.GetBytes(Pages.Secret), "application/octet-stream"));

        Proxies.Add(host.Name, proxy.Address);
        var request = Proxied(host.Url("/")) with
        {
            Needs = FetchNeeds.Plain with { Mode = BrowserMode.Always }
        };

        // Act
        var outcome = await Fetcher.FetchAsync(request, Ct);

        // Assert
        TextOf(outcome.Page).Should().Be(Pages.Secret);
        outcome.Attempts.Select(attempt => attempt.Rung).Should().Equal(FetchRung.ProxyBrowser, FetchRung.ProxyHttp);
    }

    [Fact]
    public async Task Given_A_File_Among_The_Pages_Of_A_Host_The_Host_Stays_Remembered()
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html(App()))
            .Answer("/file", SiteAnswers.Bytes(Encoding.UTF8.GetBytes(Pages.Secret), "application/octet-stream"));

        await FetchAsync(host.Url("/"));

        // Act
        var outcome = await FetchAsync(host.Url("/file"));
        var profile = await FindProfileAsync(host);

        // Assert
        profile!.Rung.Should().Be(FetchRung.Browser);
        TextOf(outcome.Page).Should().Be(Pages.Secret);
        outcome.Attempts.Select(attempt => attempt.Rung).Should().Equal(FetchRung.Browser, FetchRung.Http);
    }

    private Task<FetchOutcome> FetchAsync(Uri url) => Fetcher.FetchAsync(PageAt(url), Ct);

    [Fact]
    public async Task Given_A_Dead_Proxy_And_One_The_Site_Refuses_Each_Is_Blamed_For_Its_Own()
    {
        // Arrange
        await using var refused = new TestSocksProxy();
        var host = Site.NewHost().Answer("/", SiteAnswers.Status(403));
        Proxies.Add(host.Name, new Uri($"socks5://127.0.0.1:{DeadPorts.Next()}"), refused.Address);

        // Act
        await Fetcher.FetchAsync(Proxied(host.Url("/")), Ct);

        // Assert
        var outcomes = Proxies.OutcomesOf(host.Name);
        outcomes.Should().EndWith(ProxyOutcome.Blocked);
        outcomes.Should().StartWith(ProxyOutcome.Unreachable);
    }

    [Fact]
    public async Task Given_A_Proxy_The_Page_Came_Through_It_Is_Said_To_Work()
    {
        // Arrange
        await using var proxy = new TestSocksProxy();
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        Proxies.Add(host.Name, proxy.Address);

        // Act
        await Fetcher.FetchAsync(Proxied(host.Url("/")), Ct);

        // Assert
        Proxies.OutcomesOf(host.Name).Should().Equal(ProxyOutcome.Worked);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_Proxy_That_Breaks_Off_It_Is_Reported_And_The_Next_One_Is_Taken(bool isSecure)
    {
        // Arrange
        await using var good = new TestProxy();
        await using var broken = new TestProxy
        {
            HangsUp = true
        };

        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        Proxies.Add(host.Name, broken.Address, good.Address);
        var request = Proxied(isSecure ? host.SecureUrl("/") : host.Url("/")) with
        {
            SkipTls = true
        };

        // Act
        var outcome = await Fetcher.FetchAsync(request, Ct);

        // Assert
        outcome.Page.StatusCode.Should().Be(200);
        outcome.Attempts[0].Reason.Should().Be("The proxy took the connection and broke it off");
        Proxies.OutcomesOf(host.Name).Should().Equal(ProxyOutcome.Unreachable, ProxyOutcome.Worked);
    }

    [Fact]
    public async Task Given_A_Proxy_That_Answers_407_And_Can_Not_Be_Asked_The_Next_One_Is_Taken()
    {
        // Arrange
        await using var good = new TestProxy();
        await using var busy = new TestProxy("crawlstone", Pages.Secret)
        {
            LeavesQuestionsWith = 429
        };

        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        Proxies.Add(host.Name, busy.Address, good.Address);

        // Act
        var outcome = await Fetcher.FetchAsync(Proxied(host.Url("/")), Ct);

        // Assert
        outcome.Page.StatusCode.Should().Be(200);
        outcome.Attempts[0].Reason.Should().Be("The proxy does not say whether it or the site asks for a password");
        Proxies.OutcomesOf(host.Name).Should().Equal(ProxyOutcome.Suspect, ProxyOutcome.Worked);
    }

    // Neither its robots.txt nor the page is the site's then
    [Fact]
    public async Task Given_A_Proxy_With_Too_Many_Requests_The_Next_One_Is_Taken()
    {
        // Arrange
        await using var good = new TestProxy();
        await using var busy = new TestProxy
        {
            RefuseWith = 429
        };

        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        Proxies.Add(host.Name, busy.Address, good.Address);

        // Act
        var outcome = await Fetcher.FetchAsync(Proxied(host.Url("/")), Ct);

        // Assert
        outcome.Page.StatusCode.Should().Be(200);
        outcome.Attempts.Should().HaveCount(2);
        Proxies.OutcomesOf(host.Name).Should().Equal(ProxyOutcome.SiteUnreachable, ProxyOutcome.Worked);
    }

    [Fact]
    public async Task Given_Two_Proxies_That_Break_Off_The_Third_Still_Gets_Its_Turn()
    {
        // Arrange
        await using var good = new TestProxy();
        await using var broken = new TestProxy
        {
            HangsUp = true
        };

        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var aliases = new[] { "/a", "/b" }.Select(path => new Uri(broken.Address, path));
        Proxies.Add(host.Name, [.. aliases, good.Address]);

        // Act
        var outcome = await Fetcher.FetchAsync(Proxied(host.Url("/")), Ct);

        // Assert
        outcome.Attempts.Should().HaveCount(3);
        outcome.Page.StatusCode.Should().Be(200);
    }

    [Theory]
    [InlineData(BrowserMode.Never)]
    [InlineData(BrowserMode.Always)]
    public async Task Given_A_Site_That_Breaks_Off_Its_Proxy_Is_Not_Suspected(BrowserMode mode)
    {
        // Arrange
        await using var proxy = new TestProxy();
        var host = Site.NewHost().Answer("/", SiteAnswers.Reset());
        Proxies.Add(host.Name, proxy.Address);
        var request = Proxied(host.Url("/")) with
        {
            Needs = FetchNeeds.Plain with { Mode = mode }
        };

        // Act
        await Record.ExceptionAsync(() => Fetcher.FetchAsync(request, Ct));

        // Assert
        host.Paths.Should().Contain("/");
        Proxies.OutcomesOf(host.Name).Should().Equal(ProxyOutcome.SiteUnreachable);
    }

    private static FetchRequest Proxied(Uri url) =>
        PageAt(url) with
        {
            Proxy = ProxyUse.Always
        };

    private string App() => Scripted($"document.querySelector('#app').textContent = '{Pages.Notice}';");

    private async Task<HostProfile?> FindProfileAsync(SiteHost host)
    {
        await using var session = NewSession();

        return await session.LoadAsync<HostProfile>(host.Name, Ct);
    }
}
