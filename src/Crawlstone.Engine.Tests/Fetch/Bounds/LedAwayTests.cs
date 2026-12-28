using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Fetch.Visits;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Scrape.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Fetch.Bounds;

// A page that leaves once an action has reached it, which may be what the caller wanted; an action has 5 s here
public class LedAwayTests(ActionFixture fixture) : TestBase(fixture), IClassFixture<ActionFixture>
{
    private const string NoAnswer = "the page was on its way to another address, which did not answer";

    private static PageAction Go => new ClickAction { Selector = "#go" };

    private static PageAction Other => new ClickAction { Selector = "#other" };

    private BrowserRung Rung => Host.Services.GetRequiredService<BrowserRung>();

    // Longer than a page may take that leaves by itself
    [Theory]
    [InlineData("location.href = '/slow'")]
    [InlineData("fetch('/session').then(() => location.href = '/slow')")]
    public async Task Given_A_Click_That_Leads_To_A_Slow_Page_It_Is_Waited_For(string script)
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var site = SiteWith($"{script}; setTimeout(() => fetch('/open'), 3500)")
            .Answer("/open", SiteAnswers.Opens(gate))
            .Answer("/slow", SiteAnswers.Held(gate.Task, SiteAnswers.Html(FormPage.Sent)));

        // Act
        var page = await LoadAsync(site, Go);

        // Assert
        page.Warnings.Should().BeEmpty();
        page.IsUnfinished.Should().BeFalse();
        page.FinalUrl.Should().Be(site.Url("/slow"));
    }

    [Fact]
    public async Task Given_A_Click_That_Leads_To_A_Silent_Address_The_Failure_Says_So()
    {
        // Arrange
        var site = SiteWith("location.href = '/silent'");

        // Act
        var load = () => LoadAsync(site, Go);

        // Assert
        var error = await load.Assert.FailsWithAsync(ErrorCode.Unprocessable);
        error.Message.Should().Be($"actions[0] (click `#go`) did not finish within 5 seconds: {NoAnswer}.");
    }

    [Fact]
    public async Task Given_A_Page_That_Leaves_A_While_After_A_Click_The_Next_One_Does_Not_Reach_It()
    {
        // Arrange
        var site = SiteWith("setTimeout(() => location.href = '/silent', 1200)");

        // Act
        var load = () => LoadAsync(site, Go, new WaitAction { Milliseconds = 1_500 }, Other);

        // Assert
        var error = await load.Assert.FailsWithAsync(ErrorCode.Unprocessable);
        error.Message.Should().Be($"actions[2] (click `#other`) did not finish within 5 seconds: {NoAnswer}.");
        site.Paths.Should().NotContain("/other");
    }

    [Fact]
    public async Task Given_A_Page_That_Leaves_For_Another_Site_By_Itself_It_Is_Read_And_Told_What_Did_Not_Run()
    {
        // Arrange
        var other = Fixture.Site.NewHost().Answer("/", SiteAnswers.Silent());
        var site = SiteWith($"setTimeout(() => location.href = '{other.Url("/")}', 100)");

        // Act
        var page = await LoadAsync(site, Go, Other);

        // Assert
        page.IsUnfinished.Should().BeTrue();
        page.FinalUrl.Should().Be(site.Url("/"));
        site.Paths.Should().NotContain("/other");
        page.Warnings.Should().Contain(warning => warning.Contains("actions[1] (click `#other`) did not run"));
    }

    private SiteHost SiteWith(string script) =>
        Fixture.Site.NewHost()
            .Answer("/session", SiteAnswers.Status(204))
            .Answer("/silent", SiteAnswers.Silent())
            .Answer("/", SiteAnswers.Html(
                $"""
                <h1>Shop</h1>
                <button id="go" onclick="{script}">Go</button>
                <button id="other" onclick="navigator.sendBeacon('/other')">Other</button>
                """));

    private Task<FetchedPage> LoadAsync(SiteHost site, params PageAction[] actions)
    {
        var page = FetchRequests.Page(site.Url("/"));
        var request = page with
        {
            Needs = page.Needs with { Actions = actions }
        };

        return Rung.FetchAsync(request, Egress.Direct, Ct);
    }
}
