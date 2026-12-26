using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Browsing;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Tests.Fetch.Browsing.Support;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Tests.Fetch.Browsing;

public class CallerScriptNavigationTests(BrowserFixture fixture) : BrowserTestBase(fixture)
{
    // The page stands still until the site has answered
    private const string Ask =
        "const ask = path => { const r = new XMLHttpRequest(); r.open('GET', path, false); r.send(); };";

    private const string Asking = $"{Ask} ask('/ran'); 5";

    // A page that takes no script for its own, in a frame of the next page
    private const string Hostile =
        "<iframe srcdoc=\"<script>Object.defineProperty(JSON, 'stringify', { get() { throw 1; } })</script>\"></iframe>";

    // Stands in what makes the world ready for scripts
    private const string Preparing = "const evaluate = eval;";

    private readonly TaskCompletionSource _isBusy = NewGate();

    private readonly TaskCompletionSource _mayLeave = NewGate();

    private readonly TaskCompletionSource _hasRun = NewGate();

    // Nothing opens it
    private readonly TaskCompletionSource _never = NewGate();

    // Each site starts to count its worlds anew, and every frame takes two numbers
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task Given_A_Click_To_Another_Site_The_Next_Script_Runs_There(int frames)
    {
        // Arrange
        using var lease = await Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var other = Other("<iframe srcdoc='frame'></iframe>", frames);
        var page = await OpenAsync(lease, First(other));
        var script = ScriptOn(page, await lease.Context.NewCDPSessionAsync(page));

        // Act
        var first = await script.RunAsync("document.title", Ct);
        await page.ClickAsync("#next");
        await page.WaitForURLAsync(other.AbsoluteUri);
        var next = await script.RunAsync("document.title", Ct);

        // Assert
        first.Value!.Value.GetString().Should().Be("First");
        next.Value!.Value.GetString().Should().Be("Other");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_Page_That_Leaves_Before_The_Script_Begins_It_Runs_On_The_Next(bool staysOnSite)
    {
        // Arrange
        const string source = "document.title";
        using var lease = await Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var other = Other();
        var host = First(other).Answer("/next", SiteAnswers.Html("<title>Other</title>"));
        var page = await OpenAsync(lease, host);
        var target = staysOnSite ? host.Url("/next") : other;
        var session = await InterruptAsync(lease, page, source, () => page.GotoAsync(target.AbsoluteUri));

        // Act
        var output = await ScriptOn(page, session).RunAsync(source, Ct);

        // Assert
        output.Value!.Value.GetString().Should().Be("Other");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task Given_A_Page_That_Leaves_Before_The_World_Is_Ready_No_Frame_Gets_The_Script(int frames)
    {
        // Arrange
        using var lease = await Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var other = Other(Hostile, frames);
        var page = await OpenAsync(lease, First(other));
        var session = await InterruptAsync(lease, page, Preparing, () => page.GotoAsync(other.AbsoluteUri));

        // Act
        var output = await ScriptOn(page, session).RunAsync("document.title", Ct);

        // Assert
        output.Value!.Value.GetString().Should().Be("Other");
    }

    [Fact]
    public async Task Given_A_Page_That_Leaves_With_A_Script_It_Never_Ran_The_Script_Fails()
    {
        // Arrange
        using var lease = await Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var other = Other();
        var host = First(other);
        var page = await OpenAsync(lease, host);
        var session = await InterruptAsync(lease, page, Asking, () => LeaveAsync(page, other, "ask('/stays');"));

        // Act
        var run = () => ScriptOn(page, session).RunAsync(Asking, Ct);

        // Assert
        await run.Should()
            .ThrowAsync<ActionFailedException>()
            .WithMessage("was cut off by a page that left, and may not have run");

        session.Starts.Should().Be(1);
        host.Paths.Should().NotContain("/ran");
    }

    [Fact]
    public async Task Given_A_Page_That_Leaves_While_The_Script_Runs_It_Has_No_Result()
    {
        // Arrange
        using var lease = await Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var answer = SiteAnswers.Held(_hasRun.Task, SiteAnswers.Html("<title>Other</title>"));
        var other = Site.NewHost().Answer("/", answer).Url("/");
        var host = First(other);
        var page = await OpenAsync(lease, host);
        var session = await InterruptAsync(lease, page, Asking, () => LeaveAsync(page, other, ""));

        // Act
        var output = await ScriptOn(page, session).RunAsync(Asking, Ct);

        // Assert
        output.Should().Be(new ScriptOutput("undefined", null));
        host.Paths.Should().ContainSingle(path => path == "/ran");
    }

    // A frame of the page shares the script's world, and who has the word could claim that the next script began
    [Theory]
    [InlineData("typeof crawlstoneBegins")]
    [InlineData("typeof document.querySelector('iframe').contentWindow.crawlstoneBegins")]
    [InlineData("typeof document.body.appendChild(document.createElement('iframe')).contentWindow.crawlstoneBegins")]
    public async Task Given_A_First_Page_And_The_Next_One_No_Script_Finds_The_Word_That_Says_It_Began(string source)
    {
        // Arrange
        using var lease = await Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var other = Other("<iframe srcdoc='frame'></iframe>", frames: 1);
        var page = await OpenAsync(lease, First(other));
        var script = ScriptOn(page, await lease.Context.NewCDPSessionAsync(page));
        await page.EvaluateAsync("document.body.append(document.createElement('iframe'))");

        // Act
        var first = await script.RunAsync(source, Ct);
        await page.ClickAsync("#next");
        await page.WaitForURLAsync(other.AbsoluteUri);
        var next = await script.RunAsync(source, Ct);

        // Assert
        first.Value!.Value.GetString().Should().Be("undefined");
        next.Value!.Value.GetString().Should().Be("undefined");
    }

    [Fact]
    public async Task Given_A_Page_That_Leaves_At_Every_Start_The_Script_Fails_After_Five()
    {
        // Arrange
        const string source = "document.title = 'Ran'";
        using var lease = await Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var other = Other();
        var page = await OpenAsync(lease, First(other));
        var session = await InterruptAsync(
            lease, page, source, () => page.GotoAsync(other.AbsoluteUri), times: int.MaxValue);

        // Act
        var run = () => ScriptOn(page, session).RunAsync(source, Ct);

        // Assert
        await run.Should()
            .ThrowAsync<ActionFailedException>()
            .WithMessage("found no page that stayed long enough to run it");

        session.Starts.Should().Be(5);
        (await page.TitleAsync()).Should().Be("Other");
    }

    // The caller has its answer by then, that the action failed
    [Fact]
    public async Task Given_An_Action_That_Was_Given_Up_Before_Its_Script_Began_It_Does_Not_Begin()
    {
        // Arrange
        using var stopping = new CancellationTokenSource();
        using var lease = await Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var page = await OpenAsync(lease, First(Other()));
        var session = await InterruptAsync(lease, page, Preparing, stopping.CancelAsync);

        // Act
        var run = () => ScriptOn(page, session).RunAsync("document.title = 'Ran'", stopping.Token);

        // Assert
        await run.Should().ThrowAsync<OperationCanceledException>();
        (await page.TitleAsync()).Should().Be("First");
    }

    // Leads to the other site by a click, or as soon as the test lets it
    private SiteHost First(Uri other)
    {
        var done = SiteAnswers.Text("");

        return Site.NewHost()
            .Answer("/", SiteAnswers.Html($"<title>First</title><a id=\"next\" href=\"{other}\">Next</a>"))
            .Answer("/leave", SiteAnswers.Tells(_isBusy, SiteAnswers.Held(_mayLeave.Task, done)))
            .Answer("/ran", SiteAnswers.Tells(_hasRun, SiteAnswers.Held(_never.Task, done)))
            .Answer("/stays", SiteAnswers.Held(_never.Task, done));
    }

    private Uri Other(string frame = "", int frames = 0)
    {
        var html = $"<title>Other</title>{string.Concat(Enumerable.Repeat(frame, frames))}";

        return Site.NewHost().Answer("/", SiteAnswers.Html(html)).Url("/");
    }

    private async Task LeaveAsync(IPage page, Uri other, string then)
    {
        var leave = $"{Ask} ask('/leave'); location.href = '{other}'; {then}";
        await page.EvaluateAsync($"setTimeout(() => {{ {leave} }}, 0)");
        await _isBusy.Task.WaitAsync(Ct);
    }

    private async Task<InterruptedSession> InterruptAsync(
        BrowserLease lease, IPage page, string call, Func<Task> before, int times = 1)
    {
        var session = await lease.Context.NewCDPSessionAsync(page);

        return new InterruptedSession(session, call, before, () => _mayLeave.TrySetResult())
        {
            Times = times
        };
    }

    private static async Task<IPage> OpenAsync(BrowserLease lease, SiteHost host)
    {
        var page = await lease.Context.NewPageAsync();
        await page.GotoAsync(host.Url("/").AbsoluteUri);

        return page;
    }

    private CallerScript ScriptOn(IPage page, ICDPSession session) =>
        new(page, session, Host.Services.GetRequiredService<NetworkClock>());

    private static TaskCompletionSource NewGate() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
