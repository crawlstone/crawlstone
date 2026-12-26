using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Tests.Fetch.Browsing.Support;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Fetch.Browsing;

// A page that leaves by itself for an address that takes the request and never answers
public class SilentAddressTests(BrowserFixture fixture) : LimitedTestBase(fixture)
{
    private const string Leave = "location.href = '/silent'";

    private const string LeaveLater = $"setTimeout(() => {Leave}, 1200)";

    [Theory]
    [InlineData(Leave)]
    [InlineData(LeaveLater)]
    [InlineData($"setInterval(() => {{ {Leave} }}, 400)")]
    [InlineData("document.body.innerHTML += '<form action=/silent method=post>'; document.forms[0].submit()")]
    public async Task Given_A_Page_That_Leaves_It_Is_Read_As_Unfinished(string script)
    {
        // Arrange
        var host = SiteWith(script);

        // Act
        var page = await LoadInTimeAsync(PageAt(host.Url("/"), needs => needs with { Wait = Pause }));

        // Assert
        page.IsUnfinished.Should().BeTrue();
        page.FinalUrl.Should().Be(host.Url("/"));
        host.Paths.Should().Contain("/silent");
        TextOf(page).Should().Contain(Pages.Article);
        page.Warnings.Should().ContainSingle(warning => warning.StartsWith("The page was on its way to another address"));
    }

    [Theory]
    [InlineData("scroll")]
    [InlineData("screenshot")]
    [InlineData("pdf")]
    [InlineData("script")]
    public async Task Given_Actions_On_A_Page_That_Leaves_Meanwhile_They_Run_On_It(string kind)
    {
        // Arrange
        var host = SiteWith(LeaveLater);
        PageAction[] actions = [new WaitAction { Milliseconds = (int)Pause.TotalMilliseconds }, ActionOf(kind)];

        // Act
        var page = await LoadInTimeAsync(PageAt(host.Url("/"), needs => needs with { Actions = actions }));

        // Assert
        page.IsUnfinished.Should().BeTrue();
        page.FinalUrl.Should().Be(host.Url("/"));
        host.Paths.Should().Contain("/silent");
        ResultsOf(page.Actions!).Should().Be(kind is "scroll" ? 0 : 1);
    }

    [Fact]
    public async Task Given_A_Screenshot_Of_A_Page_That_Leaves_It_Shows_That_Page()
    {
        // Arrange
        var host = SiteWith(LeaveLater);
        var shot = new ScreenshotSpec(FullPage: true, null, ImageFormat.Png, null);

        // Act
        var page = await LoadInTimeAsync(
            PageAt(host.Url("/"), needs => needs with { Screenshot = shot, Wait = Pause }));

        // Assert
        page.IsUnfinished.Should().BeTrue();
        page.Screenshot.Should().NotBeNull();
    }

    [Fact]
    public async Task Given_A_Next_Page_That_Is_Merely_Slow_It_Is_Read()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var host = Site.NewHost()
            .Answer("/open", SiteAnswers.Opens(gate))
            .Answer("/slow", SiteAnswers.Held(gate.Task, SiteAnswers.Html(Pages.Page)))
            .Answer("/", SiteAnswers.Html(
                $"{Pages.Notice}<script>location.href = '/slow'; setTimeout(() => fetch('/open'), 7000)</script>"));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        TextOf(page).Should().Contain(Pages.Title);
        page.FinalUrl.Should().Be(host.Url("/slow"));
        page.IsUnfinished.Should().BeFalse();
        page.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Time_That_Is_Gone_Already_The_Page_Before_Is_Read_Within_The_Rest()
    {
        // Arrange
        var clock = new NetworkClock(new HurriedClock(TimeSpan.FromSeconds(5)));
        var fetcher = ActivatorUtilities.CreateInstance<PageFetcher>(Host.Services, clock);
        var request = PageAt(SiteWith(LeaveLater).Url("/"), needs => needs with { Wait = Pause });

        // Act
        var outcome = await fetcher.FetchAsync(request, Ct);

        // Assert
        outcome.Page.IsUnfinished.Should().BeTrue();
        outcome.Attempts.Should().ContainSingle();
    }

    // Longer than the page stays
    private static TimeSpan Pause { get; } = TimeSpan.FromMilliseconds(1_500);

    private SiteHost SiteWith(string script) =>
        Site.NewHost()
            .Answer("/silent", SiteAnswers.Silent())
            .Answer("/", SiteAnswers.Html($"<body>{Pages.Article}<script>{script}</script>"));

    private static PageAction ActionOf(string kind) =>
        kind switch
        {
            "scroll" => new ScrollAction(),
            "screenshot" => new ScreenshotAction { FullPage = true },
            "pdf" => new PdfAction(),
            _ => new ScriptAction { Source = "1 + 1" }
        };

    private static int ResultsOf(ActionResults results) =>
        results.Screenshots.Count + results.Scripts.Count + results.Pdfs.Count;
}
