using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Browsing;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Tests.Fetch.Browsing.Support;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Tests.Fetch.Browsing;

// A page that goes on in the very moment Crawlstone calls it back or reads it. A call that the next page interrupts is
// made there again, so each look at such a page makes two
public class PageVisitTests(BrowserFixture fixture) : BrowserTestBase(fixture)
{
    private const string Stop = "Page.stopLoading";

    // The next page answers a second after this one left for it
    private const string ComeHome = "url => { location.href = url; setTimeout(() => fetch('/open'), 1000); }";

    // Of which a page that leaves by itself has half
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(4);

    [Fact]
    public async Task Given_A_Next_Page_That_Comes_Just_Before_The_Stop_It_Is_Read_As_Unfinished()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var host = Site.NewHost()
            .Answer("/next", SiteAnswers.Held(gate.Task, SiteAnswers.Html(Pages.Page, 404)))
            .Answer("/", SiteAnswers.Html($"{Pages.Article}<script>location.href = '/next'</script>"));

        // Act
        var page = await VisitAsync(host, Stop, async page =>
        {
            gate.SetResult();
            await page.WaitForURLAsync(host.Url("/next").AbsoluteUri, new() { WaitUntil = WaitUntilState.Commit });
        });

        // Assert
        page.StatusCode.Should().Be(404);
        page.Warnings.Should().BeEmpty();
        page.IsUnfinished.Should().BeTrue();
        TextOf(page).Should().Contain(Pages.Title);
        page.FinalUrl.Should().Be(host.Url("/next"));
    }

    [Fact]
    public async Task Given_A_Page_That_Goes_On_As_It_Is_Read_Status_And_Text_Are_Those_Of_The_Next_One()
    {
        // Arrange
        var hasLeft = false;
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Article));

        // Act
        var page = await VisitAsync(host, PageSnapshot.Html, async page =>
        {
            if (hasLeft) return;

            hasLeft = true;
            host.Answer("/", SiteAnswers.Html(Pages.Page, 404));
            await GoOnAsync(page, host);
        });

        // Assert
        page.StatusCode.Should().Be(404);
        page.IsUnfinished.Should().BeFalse();
        TextOf(page).Should().Contain(Pages.Title);
    }

    [Fact]
    public async Task Given_A_Page_That_Goes_On_At_Each_Look_It_Is_Unfinished()
    {
        // Arrange
        var goesOn = false;
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));

        // Act
        var page = await VisitAsync(host, PageSnapshot.Html, page =>
        {
            goesOn = !goesOn;
            return goesOn ? GoOnAsync(page, host) : Task.CompletedTask;
        });

        // Assert
        page.IsUnfinished.Should().BeTrue();
        TextOf(page).Should().Contain(Pages.Title);
    }

    [Fact]
    public async Task Given_A_Page_That_Goes_On_While_Its_Picture_Is_Taken_It_Is_Unfinished_And_Keeps_Its_Address()
    {
        // Arrange
        var hasLeft = false;
        var spec = new ScreenshotSpec(FullPage: true, Quality: null, ImageFormat.Png, Viewport: null);
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html(Pages.Page))
            .Answer("/next", SiteAnswers.Html(Pages.Article));

        // Act
        var page = await VisitAsync(host, PageScroller.ScrollThrough, page =>
        {
            if (hasLeft) return Task.CompletedTask;

            hasLeft = true;
            return GoOnAsync(page, host, "/next");
        }, needs => needs with { Screenshot = spec });

        // Assert
        page.IsUnfinished.Should().BeTrue();
        page.FinalUrl.Should().Be(host.Url("/"));
        TextOf(page).Should().Contain(Pages.Title);
    }

    // It was read where none of its actions may run, so none of their waits comes any more
    [Fact]
    public async Task Given_A_Page_That_Comes_Home_As_It_Is_Read_Elsewhere_The_Waits_Of_Its_Actions_Count_No_More()
    {
        // Arrange
        var hasLeft = false;
        var gate = new TaskCompletionSource();
        var asked = new TaskCompletionSource();
        var (host, other) = (Site.NewHost(), Site.NewHost());
        var home = SiteAnswers.Held(gate.Task, SiteAnswers.Html(Pages.Page));
        PageAction[] actions = [new WaitAction { Milliseconds = (int)Timeouts.Fetch.TotalMilliseconds }];

        other.Answer("/open", SiteAnswers.Opens(gate)).Answer("/", SiteAnswers.Html(Pages.Article));
        host.Answer("/in", SiteAnswers.Tells(asked, home)).Answer("/", SiteAnswers.Redirect(other.Url("/")));

        // Act
        var page = await VisitAsync(host, PageSnapshot.Html, async page =>
        {
            if (hasLeft) return;

            hasLeft = true;
            await page.EvaluateAsync(ComeHome, host.Url("/in").AbsoluteUri);
            await asked.Task.WaitAsync(Ct);
        }, needs => needs with { Actions = actions }, Timeouts.Fetch);

        // Assert
        page.IsUnfinished.Should().BeFalse();
        TextOf(page).Should().Contain(Pages.Title);
        page.FinalUrl.Should().Be(host.Url("/in"));
    }

    private static Task GoOnAsync(IPage page, SiteHost host, string path = "/") =>
        page.GotoAsync(host.Url(path).AbsoluteUri, new() { WaitUntil = WaitUntilState.Commit });

    private async Task<FetchedPage> VisitAsync(
        SiteHost host, string call, Func<IPage, Task> before, Func<FetchNeeds, FetchNeeds>? change = null,
        TimeSpan? timeout = null)
    {
        var limit = timeout ?? Limit;
        using var own = await Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var context = SessionContext.Around(own.Context, (page, session) =>
            new InterruptedSession(session, call, () => before(page), after: () => { })
            {
                Times = int.MaxValue
            });

        using var lease = new BrowserLease(context, own.Session, own.Chrome, _ => { });
        var clock = Host.Services.GetRequiredService<NetworkClock>();
        var limits = new PageLimits(
            Bytes: 1024 * 1024,
            Quiet: TimeSpan.FromMilliseconds(100),
            LongestSettle: TimeSpan.FromSeconds(1),
            LongestAction: limit);

        var plan = new VisitPlan(
            Request: PageAt(host.Url("/"), change ?? (needs => needs)),
            Languages: "de",
            Admit: _ => Task.CompletedTask,
            Limits: limits,
            Patience: new PagePatience(limit, clock));

        var visit = await PageVisit.CreateAsync(lease, plan, clock);

        return await visit.LoadAsync(Ct).WaitAsync(Timeouts.Fetch, TimeProvider.System, Ct);
    }
}
