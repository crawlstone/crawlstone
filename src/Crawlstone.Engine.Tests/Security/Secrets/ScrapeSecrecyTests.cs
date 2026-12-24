using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Tests.Security.Secrets.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Security.Secrets;

// A page behind a login: its URL, the caller's headers and what is typed into it are secrets
public class ScrapeSecrecyTests(SecrecyFixture fixture) : SecrecyTestBase(fixture)
{
    private const string Page = "<title>Preise</title><main><p>Zirbenholz aus Tirol</p><input id='name'></main>";

    [Theory]
    [InlineData("never")]
    [InlineData("always")]
    public async Task Given_A_Page_That_Loads_Neither_Log_Nor_Span_Holds_Its_Secrets(string browser)
    {
        // Arrange
        var site = Site.NewHost().Answer("/", SiteAnswers.Html(Page));
        var url = site.Url($"/{Secrets.Query}");

        // Act
        var (_, record) = await PostAsync(PostScrapeEndpoint.Route, RequestOf(url, browser), 200);

        // Assert
        Leaks.Should().BeEmpty();
        TextOf(record).Should().NotContainAny(HiddenInTheRequestLog);
        site.Requests[^1].Header("X-Kunde").Should().Be(Secrets.Header);
        Spans.Should().Contain(line => line.StartsWith(SpanOf(browser)));
        Spans.Should().Contain(line => line.Contains(PostScrapeEndpoint.Route));
        Fixture.Log.Lines.Should().Contain(line => line.Contains(PostScrapeEndpoint.Route));
    }

    [Theory]
    [InlineData("reset", 502, "never")]
    [InlineData("reset", 502, "always")]
    [InlineData("circle", 502, "never")]
    [InlineData("circle", 502, "always")]
    [InlineData("inside", 400, "never")]
    [InlineData("inside", 400, "always")]
    [InlineData("nowhere", 502, "never")]
    [InlineData("nowhere", 502, "always")]
    [InlineData("silent", 408, "never")]
    [InlineData("silent", 408, "always")]
    public async Task Given_A_Page_That_Fails_No_Log_Span_Or_Error_Holds_Its_Secrets(
        string way, int status, string browser)
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var site = Failing(way, gate.Task);
        var request = RequestOf(site.Url($"/{Secrets.Query}"), browser, way is "silent" ? 2_000 : 30_000);

        // Act
        var (error, record) = await PostAsync(PostScrapeEndpoint.Route, request, status);
        gate.SetResult();

        // Assert
        site.Paths.Should().Contain($"/{Secrets.Query}");
        Spans.Should().Contain(line => line.StartsWith(SpanOf(browser)));
        Leaks.Should().BeEmpty();
        error.Should().NotContainAny(Hidden);
        TextOf(record).Should().NotContainAny(HiddenInTheRequestLog);
    }

    [Theory]
    [InlineData("never")]
    [InlineData("always")]
    public async Task Given_A_Page_Its_Robots_Txt_Closes_No_Log_Span_Or_Error_Holds_Its_Secrets(string browser)
    {
        // Arrange
        var site = Site.NewHost().Robots("User-agent: *\nDisallow: /");
        var request = RequestOf(site.Url($"/{Secrets.Query}"), browser);

        // Act
        var (error, record) = await PostAsync(PostScrapeEndpoint.Route, request, 403);

        // Assert
        Leaks.Should().BeEmpty();
        site.Paths.Should().Equal("/robots.txt");
        error.Should().NotContainAny(Hidden);
        TextOf(record).Should().NotContainAny(HiddenInTheRequestLog);
    }

    [Fact]
    public async Task Given_A_Script_That_Throws_A_Secret_Nothing_Holds_It()
    {
        // Arrange
        var site = Site.NewHost().Answer("/", SiteAnswers.Html(Page));
        var request = RequestWith(
            site,
            new { type = "script", source = $"document.title = '{Secrets.Script}'" },
            new { type = "script", source = $"throw new Error('{Secrets.Script}')" });

        // Act
        var (error, record) = await PostAsync(PostScrapeEndpoint.Route, request, 422);

        // Assert
        Leaks.Should().BeEmpty();
        error.Should().Contain("actions[1] (script) threw an error");
        error.Should().NotContainAny(Hidden);
        TextOf(record).Should().NotContainAny(HiddenInTheRequestLog);
    }

    [Fact]
    public async Task Given_Actions_That_Type_A_Secret_Lead_To_One_And_Then_Fail_Nothing_Holds_Them()
    {
        // Arrange
        var away = $"/away?token={Secrets.Token}";
        var site = Site.NewHost().Answer("/", SiteAnswers.Html(Page)).Answer("/away", SiteAnswers.Html(Page));
        var request = RequestWith(
            site,
            new { type = "type", selector = "#name", text = Secrets.Typed },
            new { type = "script", source = $"location = '{away}'" },
            new { type = "script", source = "throw new Error('No more.')" });

        // Act
        var (error, record) = await PostAsync(PostScrapeEndpoint.Route, request, 422);

        // Assert
        Leaks.Should().BeEmpty();
        site.Paths.Should().Contain(away);
        error.Should().Contain("actions[2] (script) threw an error");
        error.Should().NotContainAny(Hidden);
        TextOf(record).Should().NotContainAny(HiddenInTheRequestLog);
    }

    private static string SpanOf(string browser) => browser is "always" ? "fetch.browser" : "fetch.http";

    private object RequestOf(Uri url, string browser, int timeoutMs = 30_000) =>
        new
        {
            url,
            browser = new { mode = browser },
            request = new { headers = Headers, timeoutMs }
        };

    private object RequestWith(SiteHost site, params object[] actions) =>
        new
        {
            url = site.Url($"/{Secrets.Query}"),
            browser = new { actions },
            request = new { headers = Headers }
        };

    private SiteHost Failing(string way, Task gate)
    {
        var site = Site.NewHost();
        var token = Secrets.Token;

        return way switch
        {
            "reset" => site
                .Answer("/", SiteAnswers.Redirect($"/next?token={token}"))
                .Answer("/next", SiteAnswers.Reset()),
            "circle" => site.Answer("/", SiteAnswers.Redirect(site.Url($"/{Secrets.Query}"))),
            "inside" => site.Answer("/", SiteAnswers.Redirect($"http://127.0.0.1:{Site.Port}/?token={token}")),
            "nowhere" => site.Answer("/", SiteAnswers.Redirect($"http://nowhere.example/?token={token}")),
            "silent" => site.Answer("/", SiteAnswers.Held(gate, SiteAnswers.Html(Page))),
            _ => throw new ArgumentOutOfRangeException(nameof(way), way, null)
        };
    }
}
