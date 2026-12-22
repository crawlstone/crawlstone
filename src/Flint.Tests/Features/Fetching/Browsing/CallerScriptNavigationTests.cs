using Flint.Features.Fetching;
using Flint.Features.Fetching.Browsing;
using Flint.Tests.Features.Fetching.Browsing.Support;
using Flint.Tests.Features.Fetching.Support;
using Flint.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;

namespace Flint.Tests.Features.Fetching.Browsing;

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
        BrowserLease lease, IPage page, string call, Func<Task> before)
    {
        var session = await lease.Context.NewCDPSessionAsync(page);

        return new InterruptedSession(session, call, before, () => _mayLeave.TrySetResult());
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
