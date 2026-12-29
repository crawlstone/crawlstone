using Crawlstone.Engine.Fetch.Gateway;
using Crawlstone.Engine.Fetch.Http;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Fetch.Visits;

// What sites see of a page Chrome loads, and where it may go
public class BrowserRequestTests(BrowserFixture fixture) : BrowserTestBase(fixture)
{
    private const string KeyHeader = "X-Api-Key";

    [Fact]
    public async Task Given_A_Secure_Site_That_Marks_Its_Answer_As_The_Gateway_S_Its_Page_Is_Read()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", context =>
        {
            context.Response.Headers[GatewayConnection.Mark] = "1";
            return SiteAnswers.Html(Pages.Page)(context);
        });

        // Act
        var page = await LoadAsync(PageAt(host.SecureUrl("/")) with { SkipTls = true });

        // Assert
        TextOf(page).Should().Contain(Pages.Title);
    }

    [Fact]
    public async Task Chrome_Says_Who_It_Is_Without_A_Word_About_Its_Missing_Window()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));

        // Act
        await LoadAsync(PageAt(host.SecureUrl("/")) with { SkipTls = true });
        var request = host.Requests.Single(request => request.Path == "/");

        // Assert
        request.Header("User-Agent").Should().Be(ChromeIdentity.UserAgent);
        request.Header("Accept-Language").Should().Be("en-US,en;q=0.9");
        request.Header("sec-ch-ua").Should().Be(ChromeIdentity.Brands);
        request.Header("sec-ch-ua-platform").Should().Be(ChromeIdentity.Platform);
        request.Headers.Should().NotContain(header => header.Value.Contains("Headless"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_Page_That_Sends_A_Form_By_Itself_Its_Streams_Go_On(bool isOld)
    {
        // Arrange
        var isSent = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html(FormPage.Streaming))
            .Answer("/order", SiteAnswers.Opens(isSent))
            .Answer("/stream", SiteAnswers.Stalled(isSent.Task));

        var url = isOld ? host.OldSecureUrl("/") : host.SecureUrl("/");

        // Act
        var page = await LoadAsync(PageAt(url) with { SkipTls = true });

        // Assert
        TextOf(page).Should().Contain("<p id=\"out\">Read to the end</p>");
        host.Forms.Should().Be(1);
    }

    [Fact]
    public async Task Given_The_Callers_Headers_Only_Their_Site_Gets_Them()
    {
        // Arrange
        var other = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page)).Answer("/data", SiteAnswers.Text("{}"));
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Redirect("/here"))
            .Answer("/data", SiteAnswers.Text("{}"))
            .Answer("/here", SiteAnswers.Html(
                $"""
                <script src="{other.Url("/data")}"></script>
                <script>fetch('/data').then(() => location = '{other.Url("/")}')</script>
                """));

        var headers = new Dictionary<string, string>
        {
            [KeyHeader] = Pages.Secret,
            ["Cookie"] = $"session={Pages.Secret}; theme=dark",
            ["Accept-Language"] = "de-AT,de;q=0.7"
        };

        // Act
        await LoadAsync(PageAt(host.Url("/")) with { Headers = headers });
        var own = host.Requests.Where(request => request.Path is "/" or "/here" or "/data").ToList();
        var others = other.Requests.Where(request => request.Path is "/" or "/data").ToList();

        // Assert
        own.Should().HaveCount(3);
        own.Should().OnlyContain(request => request.Header(KeyHeader) == Pages.Secret);
        own.Should().OnlyContain(request => request.Header("Cookie") == $"session={Pages.Secret}; theme=dark");
        others.Should().HaveCount(2);
        others.Should().OnlyContain(request => request.Header("Accept-Language") == "de-AT,de;q=0.7");
        others.SelectMany(request => request.Headers).Should().NotContain(header => header.Value.Contains(Pages.Secret));
    }

    [Theory]
    [InlineData("/consent/", true)]
    [InlineData("/news/", false)]
    public async Task Given_A_Consent_Service_Only_The_Page_That_Is_There_For_Consent_Gets_It(string path, bool isAsked)
    {
        // Arrange
        var host = Site.NewHost();
        var service = $"{host.Name}.consentmanager.net";
        var tracker = $"{host.Name}.hotjar.com";
        host.Answer("/", SiteAnswers.Redirect(path))
            .Answer(path, SiteAnswers.Html(
                $"<script src='http://{service}/a.js'></script><script src='http://{tracker}/a.js'></script>{Pages.Article}"));

        // Act
        await LoadAsync(PageAt(host.Url("/"), needs => needs with { BlockAds = true }));

        // Assert
        Site.Resolver.Lookups.Contains(service).Should().Be(isAsked);
        Site.Resolver.Lookups.Should().NotContain(tracker);
    }

    [Theory]
    [InlineData("<script>location = '{0}'</script>")]
    [InlineData("<meta http-equiv=refresh content='0; url={0}'>")]
    public async Task Given_A_Site_Whose_Robots_Txt_Forbids_It_The_Page_Does_Not_Lead_There(string html)
    {
        // Arrange
        var closed = Site.NewHost().Robots("User-agent: *\nDisallow: /").Answer("/", SiteAnswers.Html(Pages.Page));
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(html.Replace("{0}", closed.Url("/").AbsoluteUri)));

        // Act
        await Loading(PageAt(host.Url("/"))).Assert.FailsWithAsync(ErrorCode.RobotsDenied);

        // Assert
        closed.Paths.Should().Equal("/robots.txt");
    }

    // Chrome goes there, and .NET calls it no address
    [Fact]
    public async Task Given_A_Redirect_To_A_Broken_Address_The_Request_Fails_At_Once()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Redirect("http://a..b/"));

        // Act
        var load = () => LoadAsync(PageAt(host.Url("/"))).WaitAsync(Timeouts.Render, TimeProvider.System, Ct);

        // Assert
        await load.Assert.FailsWithAsync(ErrorCode.ConnectionFailed);
    }

    [Theory]
    [InlineData("Set-Cookie")]
    [InlineData("Cookie2")]
    public async Task Given_A_Header_Chrome_Refuses_The_Page_Comes_Without_It(string name)
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var headers = new Dictionary<string, string>
        {
            [name] = Pages.Secret,
            [KeyHeader] = Pages.Secret
        };

        // Act
        var request = PageAt(host.Url("/")) with { Headers = headers };
        await LoadAsync(request).WaitAsync(Timeouts.Render, TimeProvider.System, Ct);
        var sent = host.Requests.Single(asked => asked.Path is "/");

        // Assert
        sent.Header(name).Should().BeNullOrEmpty();
        sent.Header(KeyHeader).Should().Be(Pages.Secret);
    }

    [Fact]
    public async Task Given_A_Redirect_Into_The_Network_The_Address_Is_Refused()
    {
        // Arrange
        var inside = new Uri($"http://127.0.0.1:{Site.Port}/");
        var host = Site.NewHost().Answer("/", SiteAnswers.Redirect(inside));

        // Act & Assert
        await Loading(PageAt(host.Url("/"))).Assert.FailsWithAsync(ErrorCode.BlockedAddress);
    }

    [Theory]
    [InlineData("file:///etc/passwd")]
    [InlineData("chrome://version")]
    [InlineData("view-source:file:///etc/passwd")]
    public async Task Given_An_Address_Inside_Chrome_The_Page_Stays_Where_It_Is(string address)
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(
            $$"""
            <body>{{Pages.Article}}<iframe src="{{address}}" width="300" height="300"></iframe>
            <script>try { location = '{{address}}'; } catch { } open('{{address}}');</script></body>
            """));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        page.FinalUrl.Should().Be(host.Url("/"));
        TextOf(page).Should().Contain(Pages.Article);
        TextOf(page).Should().NotContain("root:");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Pictures_Load_Only_For_A_Screenshot(bool isShot)
    {
        // Arrange
        var spec = new ScreenshotSpec(false, null, ImageFormat.Png, null);
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(
            $"<body>{Pages.Article}<img src='/a.png'><video src='/b.mp4'></video></body>"));

        // Act
        await LoadAsync(PageAt(host.Url("/"), needs => needs with { Screenshot = isShot ? spec : null }));

        // Assert
        host.Paths.Should().NotContain("/b.mp4");
        host.Paths.Contains("/a.png").Should().Be(isShot);
    }

    [Fact]
    public async Task Given_An_Untrusted_Certificate_The_Page_Fails_As_One()
    {
        // Arrange
        var host = Site.NewHost();
        var request = PageAt(host.SecureUrl("/"));

        // Act
        var error = await Loading(request).Assert.FailsWithAsync(ErrorCode.TlsFailed);

        // Assert
        error.Message.Should().Contain(host.Name);
    }
}
