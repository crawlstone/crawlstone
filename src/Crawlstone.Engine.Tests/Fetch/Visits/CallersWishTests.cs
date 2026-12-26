using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Chrome;
using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Visits;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Options;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Tests.Fetch.Visits;

// What Crawlstone gives up early to read the page that is there, unless the caller asked for what comes
public class CallersWishTests(BrowserFixture fixture) : LimitedTestBase(fixture)
{
    // The next page comes after half of the time, before the last fifth of it
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(16);

    private const int SlowMs = 10_000;

    // More than the last fifth
    private const int WaitMs = 4_000;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_An_Element_Of_The_Next_Page_A_Slow_One_Is_Waited_For(bool isAction)
    {
        // Arrange
        var host = LeavingSlowly();

        // Act
        var page = await LoadAsync(WaitingFor("#there", host, isAction)).WaitAsync(Limit, TimeProvider.System, Ct);

        // Assert
        page.IsUnfinished.Should().BeFalse();
        TextOf(page).Should().Contain(Pages.Title);
        page.FinalUrl.Should().Be(host.Url("/slow"));
    }

    [Fact]
    public async Task Given_An_Element_Of_A_Later_Action_A_Slow_Next_Page_Is_Waited_For()
    {
        // Arrange
        var host = LeavingSlowly();
        PageAction[] actions = [new WaitAction { Milliseconds = 100 }, new WaitAction { Selector = "#there" }];
        var request = Limited(host, needs => needs with { Actions = actions });

        // Act
        var page = await LoadAsync(request).WaitAsync(Limit, TimeProvider.System, Ct);

        // Assert
        page.IsUnfinished.Should().BeFalse();
        page.FinalUrl.Should().Be(host.Url("/slow"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_An_Element_Of_A_Page_That_Leaves_For_Nothing_It_Is_Read_In_Time(bool isAction)
    {
        // Arrange
        var host = LeavingForNothing();

        // Act
        var page = await LoadAsync(WaitingFor("#there", host, isAction)).WaitAsync(Limit, TimeProvider.System, Ct);

        // Assert
        page.IsUnfinished.Should().BeTrue();
        page.FinalUrl.Should().Be(host.Url("/"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_A_Wait_Behind_The_Element_Of_Such_A_Page_It_Is_Read_In_Time_Too(bool isAction)
    {
        // Arrange
        var host = LeavingForNothing();
        PageAction[] actions = isAction ? [new WaitAction { Milliseconds = WaitMs }] : [];
        var request = Limited(host, needs => needs with
        {
            Actions = actions,
            WaitSelector = "#there",
            Wait = isAction ? TimeSpan.Zero : TimeSpan.FromMilliseconds(WaitMs)
        });

        // Act
        var page = await LoadAsync(request).WaitAsync(Limit, TimeProvider.System, Ct);

        // Assert
        page.IsUnfinished.Should().BeTrue();
        page.FinalUrl.Should().Be(host.Url("/"));
    }

    [Fact]
    public async Task Given_A_Page_That_Went_To_Another_Site_The_Waits_Of_The_Actions_Take_None_Of_Its_Time()
    {
        // Arrange
        var other = LeavingAfter(0, SlowMs / 2);
        var host = Site.NewHost().Answer("/", Leaving(other.Url("/")));
        PageAction[] actions = [new WaitAction { Milliseconds = 12_000 }];

        // Act
        var page = await LoadAsync(Limited(host, needs => needs with { Actions = actions }))
            .WaitAsync(Limit, TimeProvider.System, Ct);

        // Assert
        page.IsUnfinished.Should().BeFalse();
        page.FinalUrl.Should().Be(other.Url("/slow"));
    }

    // Of the hops of a sign-in only the last leads home, where the action finds its element
    [Fact]
    public async Task Given_A_Way_Home_Over_Two_Other_Sites_An_Action_Behind_It_Waits_For_A_Slow_One()
    {
        // Arrange
        var clock = new SkippingClock();
        var gate = new TaskCompletionSource();
        var (host, first, second) = (Site.NewHost(), Site.NewHost(), Site.NewHost());
        first.Answer("/open", SiteAnswers.Opens(gate)).Answer("/", Leaving(second.Url("/"), slowMs: 1_000));
        second.Answer("/", context =>
        {
            clock.Skip(Timeouts.Tracked * 3);
            return SiteAnswers.Held(gate.Task, Leaving(host.Url("/in")))(context);
        });
        host.Answer("/", Leaving(first.Url("/"))).Answer("/in", SiteAnswers.Html(
            $"<h1>{Pages.Title}</h1><button onclick=\"this.id = 'done'\">Go</button>"));

        var rung = ActivatorUtilities.CreateInstance<BrowserRung>(Host.Services, new NetworkClock(clock));
        PageAction[] actions = [new ClickAction { Selector = "button" }, new WaitAction { Selector = "#done" }];
        var request = PageAt(host.Url("/"), needs => needs with { Actions = actions }) with
        {
            Timeout = Timeouts.Tracked * 5
        };

        // Act
        var page = await rung.FetchAsync(request, Egress.Direct, Ct);

        // Assert
        page.Warnings.Should().BeEmpty();
        page.IsUnfinished.Should().BeFalse();
        TextOf(page).Should().Contain("done");
        page.FinalUrl.Should().Be(host.Url("/in"));
    }

    [Fact]
    public async Task Given_A_Wait_That_Is_Over_It_Takes_None_Of_The_Time_Of_The_Next_Page()
    {
        // Arrange
        var host = LeavingAfter(SlowMs, 1_500);
        PageAction[] actions = [new WaitAction { Milliseconds = 9_000 }, new WaitAction { Selector = "#there" }];

        // Act
        var page = await LoadAsync(Limited(host, needs => needs with { Actions = actions }))
            .WaitAsync(Limit, TimeProvider.System, Ct);

        // Assert
        page.IsUnfinished.Should().BeFalse();
        page.FinalUrl.Should().Be(host.Url("/slow"));
    }

    [Fact]
    public async Task Given_A_Wait_For_A_Place_It_Takes_Of_The_Time_The_Page_Has()
    {
        // Arrange
        var clock = new SkippingClock();
        var host = Site.NewHost().Answer("/", SiteAnswers.Unfinished(Pages.Article, new TaskCompletionSource().Task));
        using var pool = ActivatorUtilities.CreateInstance<BrowserPool>(
            Host.Services, new FixedOptions<BrowserSettings>(OnePlace()));

        var rung = ActivatorUtilities.CreateInstance<BrowserRung>(Host.Services, pool, new NetworkClock(clock));
        var place = await pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);

        // Act
        var loading = rung.FetchAsync(PageAt(host.Url("/")), Egress.Direct, Ct);
        clock.Skip(Timeouts.Fetch * 2 / 3);
        place.Dispose();
        var page = await loading.WaitAsync(Timeouts.Fetch / 3, TimeProvider.System, Ct);
        await pool.StopAsync(Ct);

        // Assert
        page.IsUnfinished.Should().BeTrue();
        TextOf(page).Should().Contain(Pages.Article);
    }

    private SiteHost LeavingSlowly() => LeavingAfter(0, SlowMs);

    // The next page answers so long after this one left for it
    private SiteHost LeavingAfter(int stayMs, int slowMs)
    {
        var gate = new TaskCompletionSource();

        return Site.NewHost()
            .Answer("/open", SiteAnswers.Opens(gate))
            .Answer("/slow", SiteAnswers.Held(gate.Task, SiteAnswers.Html($"<h1 id=there>{Pages.Title}</h1>")))
            .Answer("/", SiteAnswers.Html(
                $$"""
                {{Pages.Article}}<script>
                  const leave = () => {
                    location.href = '/slow';
                    setTimeout(() => fetch('/open'), {{slowMs}});
                  };
                  setTimeout(leave, {{stayMs}});
                </script>
                """));
    }

    // For a page whose site answers once `/open` of this one is asked for, so long after it left
    private RequestDelegate Leaving(Uri next, int slowMs = 0) =>
        SiteAnswers.Html(
            $"""
            {Pages.Article}<script>
              location.href = '{next}';
              if ({slowMs}) setTimeout(() => fetch('/open'), {slowMs});
            </script>
            """);

    private SiteHost LeavingForNothing() =>
        Site.NewHost()
            .Answer("/silent", SiteAnswers.Silent())
            .Answer("/", SiteAnswers.Html(
                $"<h1 id=there>{Pages.Title}</h1>{Pages.Article}<script>location.href = '/silent'</script>"));

    private static FetchRequest WaitingFor(string selector, SiteHost host, bool isAction)
    {
        PageAction[] actions = isAction ? [new WaitAction { Selector = selector }] : [];

        return Limited(host, needs => needs with
        {
            Actions = actions,
            WaitSelector = isAction ? null : selector
        });
    }

    private static FetchRequest Limited(SiteHost host, Func<FetchNeeds, FetchNeeds> change) =>
        PageAt(host.Url("/"), change) with
        {
            Timeout = Limit
        };

    private static BrowserSettings OnePlace() =>
        new()
        {
            MaxPages = 1
        };
}
