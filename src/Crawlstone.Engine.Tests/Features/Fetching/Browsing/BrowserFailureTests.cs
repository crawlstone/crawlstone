using System.Diagnostics;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Fetching.Browsing;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Features.Fetching.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Tests.Features.Fetching.Browsing;

public class BrowserFailureTests(BrowserFixture fixture) : BrowserTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Chrome_That_Crashes_With_The_Page_It_Loads_In_The_Next_One()
    {
        // Arrange
        using var other = await Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var host = Site.NewHost().Answer("/", SiteAnswers.InTurn(
            context =>
            {
                other.Chrome.Identity.Kill();
                return SiteAnswers.Held(new TaskCompletionSource().Task, SiteAnswers.Status(200))(context);
            },
            SiteAnswers.Html(Pages.Page)));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        other.IsLost.Should().BeTrue();
        TextOf(page).Should().Contain(Pages.Title);
    }

    [Fact]
    public async Task Given_A_Page_That_Takes_Its_Tab_Down_Only_That_Page_Fails()
    {
        // Arrange
        using var other = await Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page + "<script src='/crash.js'></script>")).Answer(
            "/crash.js",
            context =>
            {
                KillTabsOf(other.Chrome.Identity);
                return SiteAnswers.Held(new TaskCompletionSource().Task, SiteAnswers.Status(200))(context);
            });

        // Act
        await Loading(PageAt(host.Url("/"))).Assert.FailsWithAsync(ErrorCode.Unprocessable);
        host.Answer("/", SiteAnswers.Html(Pages.Page));
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        page.StatusCode.Should().Be(200);
    }

    // A page that says no isn't asked whether it is filled, so nothing but the wait for the next one is under way
    [Theory]
    [InlineData("<script>setTimeout(() => location.href = '/silent', 1200)</script>", 404)]
    [InlineData("<meta http-equiv=refresh content='2;url=/silent'>", 200)]
    public async Task Given_A_Chrome_That_Ends_While_Its_Page_Leaves_The_Next_One_Loads_It(string leave, int status)
    {
        // Arrange
        var hasLeft = new TaskCompletionSource();
        var host = Site.NewHost()
            .Answer("/silent", SiteAnswers.Tells(hasLeft, SiteAnswers.Silent()))
            .Answer("/", SiteAnswers.InTurn(SiteAnswers.Html(Pages.Article + leave, status), SiteAnswers.Html(Pages.Page)));

        using var other = await Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);

        // Act
        var loading = LoadAsync(PageAt(host.Url("/"), needs => needs with { Wait = TimeSpan.FromMilliseconds(1_500) }));
        await hasLeft.Task.WaitAsync(Timeouts.Fetch, TimeProvider.System, Ct);
        other.Chrome.Identity.Kill();
        var page = await loading.WaitAsync(Timeouts.Fetch, TimeProvider.System, Ct);

        // Assert
        TextOf(page).Should().Contain(Pages.Title);
        host.Paths.Count(path => path is "/").Should().Be(2);
    }

    [Theory]
    [InlineData("<script>while (true) { }</script>")]
    [InlineData("<script src='/never.js'></script>")]
    public async Task Given_A_Caller_That_Gives_Up_The_Page_Is_Closed_And_Its_Place_Free(string html)
    {
        // Arrange
        var gate = new TaskCompletionSource();
        using var impatient = new CancellationTokenSource();
        var host = Site.NewHost()
            .Answer("/seen.png", SiteAnswers.Opens(gate))
            .Answer("/seen.js", SiteAnswers.Opens(gate))
            .Answer("/never.js", SiteAnswers.Held(new TaskCompletionSource().Task, SiteAnswers.Status(200)))
            .Answer("/", SiteAnswers.Html($"<script src='/seen.js'></script>{html}"));

        var loading = Rung.FetchAsync(PageAt(host.Url("/")), Egress.Direct, impatient.Token);
        var load = () => loading;

        // Act
        await gate.Task.WaitAsync(Ct);
        await impatient.CancelAsync();
        await load.Should().ThrowAsync<OperationCanceledException>();
        var leases = await Task.WhenAll(Enumerable
            .Range(0, 4)
            .Select(_ => Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct)));

        // Assert
        Pool.Places.Taken.Should().Be(4);
        leases.Should().OnlyContain(lease => !lease.IsLost);
        Array.ForEach(leases, lease => lease.Dispose());
    }

    [Fact]
    public async Task Given_A_File_The_Http_Rung_Is_Told_Where_It_Is()
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/go", SiteAnswers.Redirect("/file").With("Set-Cookie", "pass=1; Path=/"))
            .Answer("/file", SiteAnswers.Bytes([1, 2, 3], "application/octet-stream"));

        // Act
        var download = await Loading(PageAt(host.Url("/go"))).Assert.ThrowsAsync<DownloadStartedException>();

        // Assert
        download.Url.Should().Be(host.Url("/file"));
        download.Cookies.Should().Be("pass=1");
    }

    [Theory]
    [InlineData("reset")]
    [InlineData("loop")]
    public async Task Given_A_Site_That_Breaks_Off_The_Connection_Is_Said_To_Have_Failed(string path)
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/reset", SiteAnswers.Reset())
            .Answer("/loop", SiteAnswers.Redirect("/loop"));

        // Act & Assert
        await Loading(PageAt(host.Url($"/{path}"))).Assert.FailsWithAsync(ErrorCode.ConnectionFailed);
    }

    // Not those of the other hosts with a Chrome, whose tests run beside these
    private static void KillTabsOf(ProcessIdentity chrome)
    {
        foreach (var id in ProcessTree.DescendantsOf(chrome.Id).Where(ProcessTree.IsTab))
        {
            using var process = Process.GetProcessById(id);
            process.Kill();
        }
    }
}
