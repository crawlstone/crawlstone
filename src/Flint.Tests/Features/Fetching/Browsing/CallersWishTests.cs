using Flint.Features.Fetching;
using Flint.Features.Fetching.Browsing;
using Flint.Tests.Features.Fetching.Browsing.Support;
using Flint.Tests.Features.Fetching.Support;
using Flint.Tests.Testing.Options;
using Flint.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;

namespace Flint.Tests.Features.Fetching.Browsing;

// What Flint gives up early to read the page that is there, unless the caller asked for what comes
public class CallersWishTests(BrowserFixture fixture) : LimitedTestBase(fixture)
{
    // The next page comes after half of the time, before the last fifth of it
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(16);

    private const int SlowMs = 10_000;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_An_Element_Of_The_Next_Page_A_Slow_One_Is_Waited_For(bool isAction)
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var host = Site.NewHost()
            .Answer("/open", SiteAnswers.Opens(gate))
            .Answer("/slow", SiteAnswers.Held(gate.Task, SiteAnswers.Html($"<h1 id=there>{Pages.Title}</h1>")))
            .Answer("/", SiteAnswers.Html(
                $"{Pages.Article}<script>location.href = '/slow'; setTimeout(() => fetch('/open'), {SlowMs})</script>"));

        // Act
        var page = await LoadAsync(WaitingFor("#there", host, isAction)).WaitAsync(Limit, TimeProvider.System, Ct);

        // Assert
        page.IsUnfinished.Should().BeFalse();
        TextOf(page).Should().Contain(Pages.Title);
        page.FinalUrl.Should().Be(host.Url("/slow"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_An_Element_Of_A_Page_That_Leaves_For_Nothing_It_Is_Read_In_Time(bool isAction)
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/silent", SiteAnswers.Silent())
            .Answer("/", SiteAnswers.Html(
                $"<h1 id=there>{Pages.Title}</h1>{Pages.Article}<script>location.href = '/silent'</script>"));

        // Act
        var page = await LoadAsync(WaitingFor("#there", host, isAction)).WaitAsync(Limit, TimeProvider.System, Ct);

        // Assert
        page.IsUnfinished.Should().BeTrue();
        page.FinalUrl.Should().Be(host.Url("/"));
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

    private static FetchRequest WaitingFor(string selector, SiteHost host, bool isAction)
    {
        PageAction[] actions = isAction ? [new WaitAction { Selector = selector }] : [];

        return PageAt(host.Url("/"), needs => needs with
        {
            Actions = actions,
            WaitSelector = isAction ? null : selector
        }) with
        {
            Timeout = Limit
        };
    }

    private static BrowserSettings OnePlace() =>
        new()
        {
            MaxPages = 1
        };
}
