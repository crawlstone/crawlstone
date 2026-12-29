using System.Text;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Map;
using Crawlstone.Engine.Map.Requests;
using Crawlstone.Engine.Proxies.Checks;
using Crawlstone.Engine.Proxies.Health;
using Crawlstone.Engine.Proxies.Options;
using Crawlstone.Engine.Proxies.Selection;
using Crawlstone.Engine.Proxies.ValueObjects;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Tests.Activity.Support;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;
using Crawlstone.Engine.Tests.Proxies.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Site;
using Npgsql;

namespace Crawlstone.Engine.Tests.Proxies;

public class PageThroughProxyTests(ProxiesFixture fixture, GostServer gost)
    : ProxiesTestBase(fixture), IClassFixture<GostServer>
{
    private const string Page = "<html><body><p>What a page behind a proxy says to its reader.</p></body></html>";

    private const string SecretHeader = "X-Caller-Token";

    private const string App =
        """
        <html><body><div id="root"></div><script>
        document.getElementById("root").innerHTML = "<p>" + "Only a browser shows this. ".repeat(12) + "</p>";
        </script></body></html>
        """;

    private IPageFetcher Fetcher => Service<IPageFetcher>();

    [Theory]
    [InlineData("http", false)]
    [InlineData("http", true)]
    [InlineData("socks5", false)]
    [InlineData("socks5", true)]
    public async Task Given_A_Proxy_The_Page_Comes_Through_It(string scheme, bool withLogin)
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Page));
        var id = await AddGostAsync(scheme, withLogin);

        // Act
        var outcome = await Fetcher.FetchAsync(Through(host.Url("/")), Ct);

        // Assert
        var log = await gost.LogAsync();
        var state = await StateOfAsync(id);
        log.Should().Contain($"{host.Name}:{Site.Port}");
        outcome.Rung.Should().Be(FetchRung.ProxyHttp);
        state.Health!.Successes.Should().BePositive();
    }

    [Theory]
    [InlineData(BrowserMode.Never)]
    [InlineData(BrowserMode.Always)]
    public async Task Given_A_Scrape_Through_A_Proxy_Its_Record_Has_The_Traffic(BrowserMode mode)
    {
        // Arrange
        await using var proxy = new TestProxy();
        await AddAsync(DetailsOf(proxy.Address));
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Page));

        var request = new ScrapeRequest
        {
            Url = host.Url("/"),
            Browser = new BrowserOptions { Mode = mode },
            Request = new RequestOptions { Proxy = ProxyUse.Always }
        };

        // Act
        var result = await Service<IScraper>().ScrapeAsync(request, Member, Ct);

        // Assert
        var record = await Host.WaitForRecordOfHostAsync(host.Name, Ct);
        result.StatusCode.Should().Be(200);
        record.ProxyBytes.Should().BeGreaterThan(proxy.Wire.Length + Page.Length);
    }

    [Fact]
    public async Task Given_A_Map_Through_A_Proxy_Its_Record_Has_The_Traffic_Of_The_Sitemap()
    {
        // Arrange
        const int size = 100_000;
        await using var proxy = new TestProxy();
        await AddAsync(DetailsOf(proxy.Address));
        Settings.Use = ProxyPolicy.Always;
        var host = Site.NewHost();
        var sitemap = $"<urlset><url><loc>{host.Url("/a")}</loc></url></urlset><!--{new string('x', size)}-->";
        host.Answer("/sitemap.xml", SiteAnswers.Text(sitemap, "application/xml"));

        var request = new MapRequest
        {
            Url = host.Url("/"),
            Sitemap = SitemapMode.Only
        };

        // Act
        await Service<ISiteMapper>().MapAsync(request, Member, Ct);

        // Assert
        var record = await Host.WaitForRecordOfHostAsync(host.Name, Ct);
        record.Kind.Should().Be(RequestKind.Map);
        record.ProxyBytes.Should().BeGreaterThan(size);
    }

    [Theory]
    [InlineData("http")]
    [InlineData("socks5")]
    public async Task Given_A_Page_That_Needs_A_Browser_It_Stays_With_Its_Proxy(string scheme)
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(App));
        await AddGostAsync(scheme, withLogin: true);
        await AddAsync(DetailsOf(gost.AddressOf(scheme, withLogin: false)));

        // Act
        var outcome = await Fetcher.FetchAsync(Through(host.Url("/")), Ct);
        await Service<ProxyHealthWriter>().FlushAsync(Ct);

        // Assert
        var used = (await Proxies.ListAsync(Ct)).Where(state => state.Health is not null);
        outcome.Rung.Should().Be(FetchRung.ProxyBrowser);
        used.Should().ContainSingle();
    }

    [Theory]
    [InlineData("http")]
    [InlineData("socks5")]
    public async Task Given_A_Wrong_Password_The_Next_Proxy_Serves_And_The_First_One_Rests(string scheme)
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Page));
        var wrong = await AddAsync(DetailsOf(gost.AddressOf(scheme, withLogin: true)) with
        {
            User = GostServer.User,
            Password = "wrong"
        });

        await AddGostAsync(scheme, withLogin: false);
        await ReportAsync(Pool, wrong, ProxyOutcome.Worked, host.Name);

        // Act
        var outcome = await Fetcher.FetchAsync(Through(host.Url("/")), Ct);

        // Assert
        var state = await StateOfAsync(wrong);
        outcome.Attempts.Should().HaveCount(2);
        outcome.Attempts[0].Reason.Should().Be("The proxy rejected the credentials");
        state.Health!.LastError.Should().Be(ProxyHealth.WrongPassword);
    }

    [Theory]
    [InlineData("http")]
    [InlineData("https")]
    public async Task Given_A_Proxy_Over_Tls_The_Page_Comes_Through_It_And_No_One_Else_Reads_The_Login(string scheme)
    {
        // Arrange
        await using var proxy = SecureProxy(Proxy.Password);
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Page));
        var id = await AddAsync(WithLogin(proxy));

        // Act
        var outcome = await Fetcher.FetchAsync(Through(UrlOf(host, scheme)) with { SkipTls = true }, Ct);

        // Assert
        var state = await StateOfAsync(id);
        outcome.Rung.Should().Be(FetchRung.ProxyHttp);
        state.Health!.Successes.Should().BePositive();
        proxy.Requests.Should().OnlyContain(line => line.StartsWith($"CONNECT {host.Name}:"));
        proxy.Wire.Should().NotContainAny(SecretsOf());
    }

    [Theory]
    [InlineData("http", BrowserMode.Never)]
    [InlineData("http", BrowserMode.Always)]
    [InlineData("https", BrowserMode.Never)]
    [InlineData("https", BrowserMode.Always)]
    [InlineData("socks5", BrowserMode.Never)]
    [InlineData("socks5", BrowserMode.Always)]
    public async Task Given_An_Https_Page_Its_Proxy_Reads_Nothing_That_Is_Meant_For_The_Site(
        string scheme, BrowserMode mode)
    {
        // Arrange
        await using var web = scheme is "https" ? SecureProxy(Proxy.Password) : new TestProxy();
        await using var socks = new TestSocksProxy();
        var address = scheme is "socks5" ? socks.Address : web.Address;
        await AddAsync(scheme is "https" ? WithLogin(web) : DetailsOf(address));
        var host = Site.NewHost();
        host.Answer("/", SiteAnswers.Redirect("/page")).Answer("/page", SiteAnswers.Html(Page));

        // Act
        var outcome = await Fetcher.FetchAsync(WithSecret(host.SecureUrl("/"), mode), Ct);

        // Assert
        var heard = scheme is "socks5" ? socks.Heard : web.Heard;
        outcome.Page.StatusCode.Should().Be(200);
        host.Requests.Where(request => request.Path == "/page").Should().ContainSingle();
        host.Requests.Single(request => request.Path == "/page").Header(SecretHeader).Should().Be(Proxy.Password);
        heard.Should().NotBeEmpty();
        heard.Should().NotContainAny(Proxy.Password, SecretHeader, "/page", "robots.txt", "GET ");
    }

    [Theory]
    [InlineData("http")]
    [InlineData("socks5")]
    public async Task Given_An_Http_Page_The_Look_At_What_A_Proxy_Reads_Finds_Its_Headers(string scheme)
    {
        // Arrange
        await using var web = new TestProxy();
        await using var socks = new TestSocksProxy();
        await AddAsync(DetailsOf(scheme is "socks5" ? socks.Address : web.Address));
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Page));

        // Act
        await Fetcher.FetchAsync(WithSecret(host.Url("/"), BrowserMode.Never), Ct);

        // Assert
        var heard = scheme is "socks5" ? socks.Heard : web.Heard;
        heard.Should().ContainAll(SecretHeader, Proxy.Password, "robots.txt");
    }

    [Theory]
    [InlineData("http")]
    [InlineData("https")]
    public async Task Given_A_Proxy_Over_Tls_The_Traffic_Has_The_Encryption_And_The_Robots_File(string scheme)
    {
        // Arrange
        const int size = 50_000;
        await using var proxy = SecureProxy(Proxy.Password);
        var robots = SiteAnswers.Text($"# {new string('x', size)}");
        var host = Site.NewHost().Answer("/robots.txt", robots).Answer("/", SiteAnswers.Html(Page));
        await AddAsync(WithLogin(proxy));
        var request = Through(UrlOf(host, scheme)) with { SkipTls = true };

        // Act
        await Fetcher.FetchAsync(request, Ct);

        // Assert
        request.Traffic.Bytes.Should().BeInRange(size + proxy.Wire.Length, size * 2);
    }

    [Theory]
    [InlineData("http")]
    [InlineData("https")]
    public async Task Given_A_Proxy_Over_Tls_That_Wants_Another_Password_It_Rests(string scheme)
    {
        // Arrange
        await using var proxy = SecureProxy(Proxy.Password.Updated);
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Page));
        var id = await AddAsync(WithLogin(proxy));

        // Act
        var failure = await Record.ExceptionAsync(() => Fetcher.FetchAsync(Through(UrlOf(host, scheme)), Ct));

        // Assert
        var state = await StateOfAsync(id);
        host.Requests.Should().BeEmpty();
        state.IsAvailable.Should().BeFalse();
        state.Health!.LastError.Should().Be(ProxyHealth.WrongPassword);
        proxy.Wire.Should().NotContainAny(SecretsOf());
        ((FetchException)failure!).Attempts[0].Reason.Should().Be("The proxy rejected the credentials");
    }

    // Whoever skips the check of a site's certificate did not mean the proxy's, which would see every password
    [Theory]
    [InlineData("http", false)]
    [InlineData("http", true)]
    [InlineData("https", true)]
    public async Task Given_A_Proxy_Whose_Certificate_Is_Not_Trusted_It_Failed_And_Never_Hears_The_Login(
        string scheme, bool skipTls)
    {
        // Arrange
        await using var proxy = new TestProxy(Proxy.User, Proxy.Password)
        {
            Certificate = SiteCertificate.Create()
        };

        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Page));
        var id = await AddAsync(WithLogin(proxy));

        // Act
        var failure = await Record.ExceptionAsync(
            () => Fetcher.FetchAsync(Through(UrlOf(host, scheme)) with { SkipTls = skipTls }, Ct));

        // Assert
        var state = await StateOfAsync(id);
        host.Requests.Should().BeEmpty();
        proxy.Requests.Should().BeEmpty();
        proxy.Wire.Should().NotBeEmpty();
        proxy.Wire.Should().NotContainAny(SecretsOf());
        state.Health!.Failures.Should().Be(1);
        ((FetchException)failure!).Attempts[0].Reason.Should().StartWith("No secure connection to the proxy");
    }

    [Fact]
    public async Task Given_A_Proxy_Without_Tls_The_Look_At_The_Wire_Finds_The_Login()
    {
        // Arrange
        await using var proxy = new TestProxy(Proxy.User, Proxy.Password);
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Page));
        await AddAsync(WithLogin(proxy));

        // Act
        await Fetcher.FetchAsync(Through(host.Url("/")), Ct);

        // Assert
        proxy.Wire.Should().ContainAny(SecretsOf());
    }

    [Fact]
    public async Task Given_Only_Dead_Proxies_The_Page_Fails_And_Says_So_And_They_Rest_Together()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Page));
        var ids = new List<Guid>();
        for (var number = 0; number < 3; number++)
        {
            ids.Add(await AddAsync(DetailsOf(new Uri($"http://127.0.0.1:{DeadPorts.Next()}"))));
        }

        // Act
        var failures = new List<Exception?>();
        for (var page = 0; page < 3; page++)
        {
            failures.Add(await Record.ExceptionAsync(() => Fetcher.FetchAsync(Through(host.Url("/")), Ct)));
        }

        // Assert
        var resting = () => Fetcher.FetchAsync(Through(host.Url("/")), Ct) as Task;
        await resting.Assert.FailsWithAsync(ErrorCode.InvalidRequest);
        host.Requests.Should().BeEmpty();
        failures.Should().AllSatisfy(failure => ((FetchException)failure!).Attempts.Should().HaveCount(3));
        (await StateOfAsync(ids[0])).Health!.Failures.Should().Be(3);
    }

    [Fact]
    public async Task Given_A_Site_That_Is_Down_The_Proxy_Is_Not_Blamed()
    {
        // Arrange
        var id = await AddGostAsync("http", withLogin: true);
        var url = new Uri($"http://{Site.NewHost().Name}:{DeadPorts.Next()}/");

        // Act
        await Record.ExceptionAsync(() => Fetcher.FetchAsync(Through(url), Ct));

        // Assert
        var state = await StateOfAsync(id);
        state.IsAvailable.Should().BeTrue();
        (state.Health?.Failures ?? 0).Should().Be(0);
    }

    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 0)]
    public async Task Given_A_Proxy_That_Breaks_Off_It_Failed_Unless_It_Brought_A_Page_A_Moment_Ago(
        bool broughtPage, int failures)
    {
        // Arrange
        await using var proxy = new TestProxy();
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Page));
        var id = await AddAsync(DetailsOf(proxy.Address));
        if (broughtPage) await Fetcher.FetchAsync(Through(host.Url("/")), Ct);
        proxy.HangsUp = true;

        // Act
        await Record.ExceptionAsync(() => Fetcher.FetchAsync(Through(host.SecureUrl("/")), Ct));

        // Assert
        var state = await StateOfAsync(id);
        proxy.Requests.Should().Contain(line => line.StartsWith("CONNECT"));
        (state.Health?.Failures ?? 0).Should().Be(failures);
    }

    // As proxies do that say nothing about a site they can't reach
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_Dead_Site_Behind_Idle_Proxies_That_Close_Connections_None_Rests(bool isSecure)
    {
        // Arrange
        var host = Site.NewHost();
        await using var first = NewProxy();
        await using var second = NewProxy();
        await using var third = NewProxy();
        var ids = new List<Guid>();
        foreach (var proxy in new[] { first, second, third })
        {
            ids.Add(await AddAsync(DetailsOf(proxy.Address)));
        }

        var url = isSecure ? host.SecureUrl("/") : host.Url("/");
        SetTestPage();

        // Act
        for (var page = 0; page < 3; page++)
        {
            await Record.ExceptionAsync(() => Fetcher.FetchAsync(Through(url), Ct));
        }

        // Assert
        var states = await Task.WhenAll(ids.Select(StateOfAsync));
        third.Requests.Should().Contain(line => line.StartsWith("CONNECT"));
        states.Should().AllSatisfy(state => state.IsAvailable.Should().BeTrue());
        states.Should().AllSatisfy(state => (state.Health?.Failures ?? 0).Should().Be(0));

        TestProxy NewProxy() =>
            new()
            {
                HangsUpOn = host.Name
            };
    }

    [Fact]
    public async Task Given_No_Test_Page_A_Proxy_That_Closes_Every_Connection_Rests_After_Three_Pages()
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            ClosesAtOnce = true
        };

        var url = Site.NewHost().Url("/");
        var id = await AddAsync(DetailsOf(proxy.Address));

        // Act
        for (var page = 0; page < 3; page++)
        {
            await Record.ExceptionAsync(() => Fetcher.FetchAsync(Through(url), Ct));
        }

        // Assert
        var state = await StateOfAsync(id);
        state.IsAvailable.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Test_Page_A_Proxy_That_Closes_Every_Connection_Rests_After_One_Page()
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            ClosesAtOnce = true
        };

        var url = Site.NewHost().Url("/");
        var id = await AddAsync(DetailsOf(proxy.Address));
        SetTestPage();

        // Act
        await Record.ExceptionAsync(() => Fetcher.FetchAsync(Through(url), Ct));
        await WaitForRestAsync(id);

        // Assert
        var state = await StateOfAsync(id);
        state.Health!.Failures.Should().BeGreaterThanOrEqualTo(3);
    }

    [Fact]
    public async Task Given_A_Test_Page_That_Is_Down_A_Proxy_That_Closes_Every_Connection_Rests_All_The_Same()
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            ClosesAtOnce = true
        };

        var url = Site.NewHost().Url("/");
        var id = await AddAsync(DetailsOf(proxy.Address));
        Settings.TestUrl = Site.NewHost().Answer("/", SiteAnswers.Status(503)).Url("/").AbsoluteUri;

        // Act
        await Record.ExceptionAsync(() => Fetcher.FetchAsync(Through(url), Ct));
        await WaitForTestAsync(id, passed: null);

        for (var page = 0; page < 3; page++)
        {
            await Record.ExceptionAsync(() => Fetcher.FetchAsync(Through(url), Ct));
        }

        // Assert
        var state = await StateOfAsync(id);
        state.IsAvailable.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Test_Page_That_Came_Back_A_Dead_Site_Does_Not_Rest_An_Idle_Proxy()
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            HangsUp = true
        };

        var dead = Site.NewHost();
        var testPage = Site.NewHost().Answer("/", SiteAnswers.Status(503));
        var id = await AddAsync(DetailsOf(proxy.Address));
        Settings.TestUrl = testPage.Url("/").AbsoluteUri;
        await Record.ExceptionAsync(() => Fetcher.FetchAsync(Through(dead.Url("/")), Ct));
        await WaitForTestAsync(id, passed: null);

        // Act
        testPage.Answer("/", SiteAnswers.Text("203.0.113.7"));
        proxy.HangsUpOn = dead.Name;
        proxy.HangsUp = false;
        Fixture.Clock.Advance(ProxyHealthStorage.TimeBetweenSuspicions);
        await Record.ExceptionAsync(() => Fetcher.FetchAsync(Through(dead.Url("/")), Ct));
        await WaitForTestAsync(id, passed: true);

        // Assert
        var state = await StateOfAsync(id);
        state.IsAvailable.Should().BeTrue();
        state.Health!.FailuresInARow.Should().Be(0);
    }

    [Theory]
    [InlineData("http", BrowserMode.Never)]
    [InlineData("http", BrowserMode.Always)]
    [InlineData("socks5", BrowserMode.Never)]
    [InlineData("socks5", BrowserMode.Always)]
    public async Task Given_A_Site_That_Asks_For_A_Proxy_Password_The_Proxy_Is_Not_Blamed(
        string scheme, BrowserMode mode)
    {
        // Arrange
        var login = SiteLogins.Asking();
        var host = Site.NewHost().Answer("/", login).Answer("/robots.txt", login);
        var id = await AddGostAsync(scheme, withLogin: true);
        var request = Through(host.Url("/")) with
        {
            Needs = FetchNeeds.Plain with { Mode = mode }
        };

        // Act
        await Record.ExceptionAsync(() => Fetcher.FetchAsync(request, Ct));

        // Assert
        var state = await StateOfAsync(id);
        host.Paths.Should().Contain("/");
        state.IsAvailable.Should().BeTrue();
        (state.Health?.Failures ?? 0).Should().Be(0);
    }

    [Fact]
    public async Task Given_A_Site_That_Asks_For_A_Password_Behind_A_Proxy_That_Can_Not_Be_Asked_It_Is_Not_Blamed()
    {
        // Arrange
        await using var proxy = new TestProxy
        {
            LeavesQuestionsWith = 429
        };

        var host = Site.NewHost().Answer("/", SiteLogins.Asking());
        var id = await AddAsync(DetailsOf(proxy.Address));
        SetTestPage();

        // Act
        var failure = await Record.ExceptionAsync(() => Fetcher.FetchAsync(Through(host.Url("/")), Ct));
        await WaitForTestAsync(id, passed: true);

        // Assert
        var state = await StateOfAsync(id);
        ((FetchException)failure!).Attempts.Should().ContainSingle();
        state.Health!.Failures.Should().Be(0);
    }

    [Fact]
    public async Task Given_Proxies_For_Every_Page_An_Open_Request_Takes_One_And_Never_Means_Never()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Page));
        await AddGostAsync("http", withLogin: true);
        Settings.Use = ProxyPolicy.Always;

        // Act
        var open = await Fetcher.FetchAsync(FetchRequests.Page(host.Url("/")), Ct);
        var direct = await Fetcher.FetchAsync(FetchRequests.Page(host.Url("/")) with { Proxy = ProxyUse.Never }, Ct);

        // Assert
        direct.Rung.Should().Be(FetchRung.Http);
        open.Rung.Should().Be(FetchRung.ProxyHttp);
    }

    [Fact]
    public async Task Given_Proxies_For_Every_Page_And_None_The_Site_Is_Not_Asked_Directly()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Page));
        Settings.Use = ProxyPolicy.Always;
        var fetch = () => Fetcher.FetchAsync(FetchRequests.Page(host.Url("/")), Ct) as Task;

        // Act
        await fetch.Assert.FailsWithAsync(ErrorCode.Unprocessable);

        // Assert
        host.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Planted_Password_Every_Look_Finds_It()
    {
        // Arrange
        using var spans = new SpanRecorder();
        string secret = Proxy.Password;

        // Act
        var traced = Planted.PlantInSpan(secret);
        var logged = Host.Services.PlantInLog(secret);
        var rows = await Host.Services.PlantInTableAsync(secret, Ct);
        var found = await DatabaseText.WithAsync(Service<NpgsqlDataSource>(), [secret], Ct);

        // Assert
        found.Should().HaveCount(rows);
        Logs.Text.Should().ContainAll(logged);
        spans.Text.Should().ContainAll(traced);
    }

    [Fact]
    public async Task Given_A_Password_Used_Refused_And_Changed_It_Is_In_No_Log_Span_Failure_Or_Table()
    {
        // Arrange
        using var spans = new SpanRecorder();
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Page));
        string[] secrets = [GostServer.Password, Proxy.Password.Updated];
        var details = DetailsOf(gost.AddressOf("http", withLogin: true)) with
        {
            User = GostServer.User,
            Password = GostServer.Password
        };

        SetTestPage();

        // Act
        var id = await AddAsync(details);
        await Fetcher.FetchAsync(Through(host.Url("/")), Ct);
        await Fetcher.FetchAsync(Through(host.SecureUrl("/")) with { SkipTls = true }, Ct);
        await ChangeAsync(id, details with { Password = Proxy.Password.Updated });
        var failure = await Record.ExceptionAsync(() => Fetcher.FetchAsync(Through(host.Url("/")), Ct));
        await Proxies.TestAsync(id, Ct);
        await Service<ProxyHealthWriter>().FlushAsync(Ct);

        // Assert
        var attempts = string.Join(' ', ((FetchException)failure!).Attempts);
        var rows = await DatabaseText.WithAsync(Service<NpgsqlDataSource>(), secrets, Ct);
        rows.Should().BeEmpty();
        spans.Text.Should().Contain("fetch.proxyhttp");
        spans.Text.Should().NotContainAny(secrets);
        $"{failure} {attempts}".Should().NotContainAny(secrets);
        Logs.Text.Should().Contain("Added the proxy");
        Logs.Text.Should().NotContainAny(secrets);
    }

    // Fails without a test of the proxy that ended like this, or with null for one that could not tell
    private async Task WaitForTestAsync(Guid id, bool? passed)
    {
        using var patience = new CancellationTokenSource(Timeouts.Projection, TimeProvider.System);

        while ((await StateOfAsync(id)).Health?.LastCheck is not { } check || check.Passed != passed)
        {
            patience.Token.ThrowIfCancellationRequested();
        }
    }

    // Each round of the worker tests a suspected proxy again; fails with the proxy still in use
    private async Task WaitForRestAsync(Guid id)
    {
        using var patience = new CancellationTokenSource(Timeouts.Projection, TimeProvider.System);

        while ((await StateOfAsync(id)).IsAvailable)
        {
            patience.Token.ThrowIfCancellationRequested();
            Fixture.Clock.Advance(ProxyCheckWorker.Interval);
        }
    }

    private FetchRequest WithSecret(Uri url, BrowserMode mode) =>
        Through(url) with
        {
            SkipTls = true,
            Needs = FetchNeeds.Plain with { Mode = mode },
            Headers = new Dictionary<string, string> { [SecretHeader] = Proxy.Password }
        };

    private TestProxy SecureProxy(string password) =>
        new(Proxy.User, password)
        {
            Certificate = TrustedCertificate.Value
        };

    private ProxyDetails WithLogin(TestProxy proxy) =>
        DetailsOf(proxy.Address) with
        {
            User = Proxy.User,
            Password = Proxy.Password
        };

    // The password as it is, and as it travels
    private string[] SecretsOf() =>
        [Proxy.Password, Convert.ToBase64String(Encoding.UTF8.GetBytes($"{Proxy.User}:{Proxy.Password.Default}"))];

    private static Uri UrlOf(SiteHost host, string scheme) =>
        scheme is "https"
            ? host.SecureUrl("/")
            : host.Url("/");

    private Task<Guid> AddGostAsync(string scheme, bool withLogin)
    {
        var details = DetailsOf(gost.AddressOf(scheme, withLogin));
        var login = details with
        {
            User = GostServer.User,
            Password = GostServer.Password
        };

        return AddAsync(withLogin ? login : details);
    }

    private static FetchRequest Through(Uri url) =>
        FetchRequests.Page(url) with
        {
            Proxy = ProxyUse.Always
        };
}
