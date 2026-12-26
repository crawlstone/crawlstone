using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Browsing;
using Crawlstone.Engine.Fetch.Http;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Tests.Fetch.Browsing.Support;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Fetch.Browsing;

// Refreshes of 0 s, which Chrome follows before anybody can read the page
public class RefreshAtOnceTests(BrowserFixture fixture) : LimitedTestBase(fixture)
{
    private const string Waiting = "<meta http-equiv=refresh content='0'><p>Bitte warten";

    private static PageAction Go => new ClickAction { Selector = "#go" };

    private IPageFetcher Fetcher => Host.Services.GetRequiredService<IPageFetcher>();

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    public async Task Given_A_Page_That_Waits_For_Its_Site_It_Is_Read_Once_It_Is_There(int reloads)
    {
        // Arrange
        var host = Site.NewHost().Answer("/", Behind(reloads, Pages.Page));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        page.Warnings.Should().BeEmpty();
        page.IsUnfinished.Should().BeFalse();
        TextOf(page).Should().Contain(Pages.Title);
        host.Paths.Should().HaveCount(reloads + 2);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("0;url=")]
    [InlineData("0;url=/")]
    public async Task Given_A_Page_That_Brings_Itself_Again_For_Ever_It_Is_Read_As_Unfinished(string content)
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html($"<meta http-equiv=refresh content='{content}'>{Pages.Page}"));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        page.IsUnfinished.Should().BeTrue();
        TextOf(page).Should().Contain(Pages.Title);
        page.Warnings.Should().Equal("The page kept refreshing at once, so Crawlstone stopped it after 5 times.");
        host.Paths.Should().Equal("/robots.txt", "/", "/", "/", "/", "/", "/");
    }

    [Fact]
    public async Task Given_A_Header_That_Refreshes_At_Once_For_Ever_The_Page_Is_Read_As_Unfinished()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page).With("Refresh", "0"));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        page.IsUnfinished.Should().BeTrue();
        TextOf(page).Should().Contain(Pages.Title);
        host.Paths.Should().Equal("/robots.txt", "/", "/", "/", "/", "/", "/");
    }

    // Each of its pages sends the next form by itself, as a login over several sites does
    [Fact]
    public async Task Given_A_Refresh_To_A_Place_In_The_Page_Its_Forms_Are_No_Refreshes()
    {
        // Arrange
        var form = "<form method=post></form><script>onload = () => setTimeout(() => document.forms[0].submit(), 100)</script>";
        var step = SiteAnswers.Html($"<meta http-equiv=refresh content='0;url=#top'>{form}");
        var steps = Enumerable.Repeat(step, 7);
        var host = Site.NewHost().Answer("/", SiteAnswers.InTurn([.. steps, SiteAnswers.Html(Pages.Page)]));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        host.Forms.Should().Be(7);
        page.IsUnfinished.Should().BeFalse();
        TextOf(page).Should().Contain(Pages.Title);
    }

    // The first visit is one over plain HTTP, where nobody reloads
    [Fact]
    public async Task Given_A_Page_That_Waits_Over_Plain_Http_Too_The_Browser_Gets_It()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", Behind(3, Pages.Page));

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/")), Ct);

        // Assert
        outcome.HasPage.Should().BeTrue();
        outcome.Warnings.Should().BeEmpty();
        outcome.Rung.Should().Be(FetchRung.Browser);
        TextOf(outcome.Page).Should().Contain(Pages.Title);
    }

    [Theory]
    [InlineData(BrowserMode.Auto)]
    [InlineData(BrowserMode.Never)]
    public async Task Given_A_Page_That_Waits_For_Ever_It_Carries_Its_Warning_And_Is_No_Page_To_Keep(BrowserMode mode)
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html($"{Waiting}{Pages.Page}"));

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/"), needs => needs with { Mode = mode }), Ct);

        // Assert
        outcome.HasPage.Should().BeFalse();
        TextOf(outcome.Page).Should().Contain(Pages.Title);
        outcome.ContentWarnings.Should().Equal(
            "The page still waited for its script when it was read, so its content may be missing.");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_Two_Pages_That_Lead_To_Each_Other_The_Last_Is_Read_As_Unfinished(bool areOfOneSite)
    {
        // Arrange
        var first = Site.NewHost();
        var second = areOfOneSite ? first : Site.NewHost();
        first.Answer("/", LeadingTo(second.Url("/other")));
        second.Answer("/other", LeadingTo(first.Url("/")));

        // Act
        var page = await LoadAsync(PageAt(first.Url("/")));

        // Assert
        page.IsUnfinished.Should().BeTrue();
        page.FinalUrl.Should().Be(second.Url("/other"));
        first.Paths.Count(path => path == "/").Should().Be(3);
        second.Paths.Count(path => path == "/other").Should().Be(3);
    }

    [Fact]
    public async Task Given_A_Page_That_Reloads_With_A_Cookie_Behind_Another_Such_Page_Both_May()
    {
        // Arrange
        var host = Site.NewHost();
        host.Answer("/", KnownBy("first", LeadingTo(host.Url("/next"))));
        host.Answer("/next", KnownBy("second", SiteAnswers.Html(Pages.Page)));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        page.IsUnfinished.Should().BeFalse();
        TextOf(page).Should().Contain(Pages.Title);
        host.Paths.Should().Equal("/robots.txt", "/", "/", "/next", "/next");
    }

    // Chrome follows it only once all has loaded, which the silent script never lets happen
    [Theory]
    [InlineData("0")]
    [InlineData("0;url=/third")]
    public async Task Given_A_Later_Page_That_Is_Still_Loading_It_Is_Read_As_Unfinished(string content)
    {
        // Arrange
        var clock = new SkippingClock();
        var host = Site.NewHost();
        host.Answer("/", LeadingTo(host.Url("/next")))
            .Answer("/silent.js", SiteAnswers.Silent())
            .Answer("/skip", SkippingAhead(clock))
            .Answer("/next", SiteAnswers.Html(
                $"""
                <meta http-equiv=refresh content='{content}'>{Pages.Page}<script async src=/silent.js></script>
                <script>setInterval(() => fetch('/skip'), 1000)</script>
                """));

        // Act
        var page = await LoadAsync(host.Url("/"), clock);

        // Assert
        page.IsUnfinished.Should().BeTrue();
        page.FinalUrl.Should().Be(host.Url("/next"));
        host.Paths.Count(path => path == "/next").Should().Be(1);
    }

    [Theory]
    [InlineData("0", "3")]
    [InlineData("3", "0")]
    public async Task Given_An_Action_That_Leads_To_A_Page_Still_Loading_It_Is_Read_As_Unfinished(
        string content, string header)
    {
        // Arrange
        var html = $"<meta http-equiv=refresh content='{content}'>{Pages.Page}<script async src=/silent.js></script>";
        var host = Site.NewHost()
            .Answer("/silent.js", SiteAnswers.Silent())
            .Answer("/next", SiteAnswers.Html(html).With("Refresh", header))
            .Answer("/", SiteAnswers.Html($"<a id=go href=/next>Weiter</a>{Pages.Page}"));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/"), needs => needs with { Actions = [Go] }));

        // Assert
        page.IsUnfinished.Should().BeTrue();
        page.FinalUrl.Should().Be(host.Url("/next"));
    }

    [Fact]
    public async Task Given_An_Action_That_Leads_On_The_Next_Page_May_Refresh_As_Often_As_The_First()
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/", Behind(5, $"<a id=go href=/next>Weiter</a>{Pages.Page}"))
            .Answer("/next", Behind(5, $"<h1>Fertig</h1>{Pages.Page}"));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/"), needs => needs with { Actions = [Go] }));

        // Assert
        page.Warnings.Should().BeEmpty();
        page.IsUnfinished.Should().BeFalse();
        TextOf(page).Should().Contain("<h1>Fertig</h1>");
    }

    [Fact]
    public async Task Given_A_Form_An_Action_Sends_To_A_Page_That_Waits_For_Ever_It_Is_Sent_Once()
    {
        // Arrange
        var form = "<form method=post action=/order><button id=go>Senden</button></form>";
        var host = Site.NewHost();
        host.Answer("/", SiteAnswers.Html($"{form}{Pages.Page}"))
            .Answer("/order", LeadingTo(host.Url("/state")))
            .Answer("/state", SiteAnswers.Html($"{Waiting}{Pages.Page}"));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/"), needs => needs with { Actions = [Go] }));

        // Assert
        host.Forms.Should().Be(1);
        page.IsUnfinished.Should().BeTrue();
        host.Paths.Count(path => path == "/state").Should().Be(5);
    }

    [Fact]
    public async Task Given_A_Page_That_Was_Stopped_A_Click_That_Loads_It_Again_Goes_Through()
    {
        // Arrange
        var stopped = $"{Waiting}<a id=go href=/>Neu laden</a>{Pages.Page}";
        var waits = Enumerable.Repeat(SiteAnswers.Html(stopped), 6);
        var host = Site.NewHost().Answer("/", SiteAnswers.InTurn([.. waits, SiteAnswers.Html("<h1>Fertig</h1>")]));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/"), needs => needs with { Actions = [Go] }));

        // Assert
        page.IsUnfinished.Should().BeFalse();
        TextOf(page).Should().Contain("<h1>Fertig</h1>");
    }

    private Task<FetchedPage> LoadAsync(Uri url, SkippingClock clock)
    {
        var rung = ActivatorUtilities.CreateInstance<BrowserRung>(Host.Services, new NetworkClock(clock));
        var request = PageAt(url) with
        {
            Timeout = Timeouts.Fetch * 4
        };

        return rung.FetchAsync(request, Egress.Direct, Ct);
    }

    // As long as such a refresh is waited for, over at once
    private static RequestDelegate SkippingAhead(SkippingClock clock) =>
        context =>
        {
            clock.Skip(MetaRefresh.LongestWait);
            return SiteAnswers.Status(StatusCodes.Status204NoContent)(context);
        };

    private static RequestDelegate Behind(int refreshes, string html)
    {
        var waits = Enumerable.Repeat(SiteAnswers.Html(Waiting), refreshes);

        return SiteAnswers.InTurn([.. waits, SiteAnswers.Html(html)]);
    }

    private RequestDelegate LeadingTo(Uri address) =>
        SiteAnswers.Html($"<meta http-equiv=refresh content='0;url={address}'>{Pages.Page}");

    // Reloads until the cookie comes back
    private static RequestDelegate KnownBy(string cookie, RequestDelegate answer) =>
        context =>
        {
            if (context.Request.Cookies.ContainsKey(cookie)) return answer(context);

            context.Response.Cookies.Append(cookie, "1");
            return SiteAnswers.Html(Waiting)(context);
        };
}
