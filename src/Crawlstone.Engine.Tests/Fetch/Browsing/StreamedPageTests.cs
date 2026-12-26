using System.Text;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Browsing;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Scrape.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Fetch.Browsing;

// A click to a page whose text comes bit by bit; an action has 5 s here, the request 30
public class StreamedPageTests(ActionFixture fixture) : TestBase(fixture), IClassFixture<ActionFixture>
{
    private FetchingTestData Pages => Data.Of<FetchingTestData>();

    [Theory]
    [InlineData(3_200)]
    [InlineData(7_000)]
    public async Task Given_A_Page_That_Takes_Most_Of_An_Action_Or_Longer_It_Comes_Whole(int milliseconds)
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var first = $"<h1>{Pages.Title}</h1><script>setTimeout(() => fetch('/open'), {milliseconds})</script>";
        var site = Fixture.Site.NewHost()
            .Answer("/open", SiteAnswers.Opens(gate))
            .Answer("/", SiteAnswers.Html("<a id=go href=/streamed>Go</a>"))
            .Answer("/streamed", Streamed(first, gate.Task, Pages.Article));

        // Act
        var page = await LoadAsync(site, new ClickAction { Selector = "#go" });

        // Assert
        page.IsUnfinished.Should().BeFalse();
        page.FinalUrl.Should().Be(site.Url("/streamed"));
        Encoding.UTF8.GetString(page.Body).Should().Contain(Pages.Article);
    }

    [Fact]
    public async Task Given_A_Page_Without_An_End_The_Next_Action_Has_It_As_It_Is()
    {
        // Arrange
        var site = Fixture.Site.NewHost()
            .Answer("/", SiteAnswers.Html("<a id=go href=/endless>Go</a>"))
            .Answer("/endless", SiteAnswers.Unfinished(Pages.Article, new TaskCompletionSource().Task));

        // Act
        var page = await LoadAsync(site, new ClickAction { Selector = "#go" }, new ScreenshotAction { FullPage = true });

        // Assert
        page.IsUnfinished.Should().BeTrue();
        page.Actions!.Screenshots.Should().ContainSingle();
    }

    private static RequestDelegate Streamed(string first, Task gate, string rest) =>
        async context =>
        {
            await SiteAnswers.Unfinished(first, gate)(context);
            await context.Response.WriteAsync(rest, context.RequestAborted);
        };

    private Task<FetchedPage> LoadAsync(SiteHost site, params PageAction[] actions)
    {
        var page = FetchRequests.Page(site.Url("/"));
        var request = page with
        {
            Needs = page.Needs with { Actions = actions }
        };

        return Host.Services.GetRequiredService<BrowserRung>().FetchAsync(request, Egress.Direct, Ct);
    }
}
