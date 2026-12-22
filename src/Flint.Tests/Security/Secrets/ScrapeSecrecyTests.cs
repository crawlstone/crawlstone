using Flint.Features.Fetching;
using Flint.Features.Scraping;
using Flint.Tests.Security.Secrets.Support;
using Flint.Tests.Testing.Site;

namespace Flint.Tests.Security.Secrets;

// A page behind a login: its URL, the caller's headers and what is typed into it are secrets
public class ScrapeSecrecyTests(SecrecyFixture fixture) : SecrecyTestBase(fixture)
{
    private const string Page = "<title>Preise</title><main><p>Zirbenholz aus Tirol</p><input id='name'></main>";

    [Theory]
    [InlineData("never", "fetch.http")]
    [InlineData("always", "fetch.browser")]
    public async Task Given_A_Page_That_Loads_Neither_Log_Nor_Span_Holds_Its_Secrets(string browser, string span)
    {
        // Arrange
        var site = Site.NewHost().Answer("/", SiteAnswers.Html(Page));
        var url = site.Url($"/{Secrets.Query}");

        // Act
        var (_, record) = await PostAsync(PostScrapeEndpoint.Route, RequestOf(url, browser), 200);

        // Assert
        Leaks.Should().BeEmpty();
        TextOf(record).Should().NotContainAny(Secrets.HiddenInTheRequestLog);
        site.Requests[^1].Header("X-Kunde").Should().Be(Secrets.Header);
        Fixture.Trace.Lines.Should().Contain(line => line.StartsWith(span) && line.Contains(site.Name));
        Fixture.Log.Lines.Should().Contain(line => line.Contains(PostScrapeEndpoint.Route));
    }

    [Theory]
    [InlineData("reset", 502, "never")]
    [InlineData("reset", 502, "always")]
    [InlineData("circle", 502, "never")]
    [InlineData("circle", 502, "always")]
    [InlineData("inside", 400, "never")]
    [InlineData("inside", 400, "always")]
    [InlineData("robots", 403, "never")]
    [InlineData("robots", 403, "always")]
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
        Leaks.Should().BeEmpty();
        error.Should().NotContainAny(Secrets.All);
        TextOf(record).Should().NotContainAny(Secrets.HiddenInTheRequestLog);
    }

    [Fact]
    public async Task Given_Text_And_A_Script_For_A_Page_That_Fails_Halfway_Nothing_Holds_Them()
    {
        // Arrange
        var site = Site.NewHost().Answer("/", SiteAnswers.Html(Page));
        var request = new
        {
            url = site.Url($"/{Secrets.Query}"),
            request = new { headers = Headers },
            browser = new
            {
                actions = new object[]
                {
                    new { type = "type", selector = "#name", text = Secrets.Typed },
                    new { type = "script", source = $"document.title = '{Secrets.Script}'" },
                    new { type = "script", source = $"throw new Error('{Secrets.Script}')" },
                    new { type = "script", source = $"location = '/away?token={Secrets.Token}'" },
                    new { type = "click", selector = "#missing" }
                }
            }
        };

        // Act
        var (_, record) = await PostAsync(PostScrapeEndpoint.Route, request, 422);

        // Assert
        Leaks.Should().BeEmpty();
        TextOf(record).Should().NotContainAny(Secrets.HiddenInTheRequestLog);
    }

    private object RequestOf(Uri url, string browser, int timeoutMs = 30_000) =>
        new
        {
            url,
            browser = new { mode = browser },
            request = new { headers = Headers, timeoutMs }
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
            "robots" => site.Robots("User-agent: *\nDisallow: /"),
            "silent" => site.Answer("/", SiteAnswers.Held(gate, SiteAnswers.Html(Page))),
            _ => throw new ArgumentOutOfRangeException(nameof(way), way, null)
        };
    }
}
