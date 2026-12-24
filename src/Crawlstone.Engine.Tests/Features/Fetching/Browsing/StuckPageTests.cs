using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Features.Fetching.Browsing.Support;
using Crawlstone.Engine.Tests.Features.Fetching.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Tests.Features.Fetching.Browsing;

// Pages of which Chrome never says that their elements are there
public class StuckPageTests(BrowserFixture fixture) : LimitedTestBase(fixture)
{
    [Theory]
    [InlineData("http", false)]
    [InlineData("http", true)]
    [InlineData("https", false)]
    [InlineData("https", true)]
    [InlineData("https over HTTP/1.1", true)]
    public async Task Given_An_Answer_That_Breaks_Off_Once_The_Page_Shows_The_Request_Fails(string way, bool hasActions)
    {
        // Arrange
        var seen = new TaskCompletionSource();
        var host = Site.NewHost()
            .Answer("/seen.js", SiteAnswers.Opens(seen))
            .Answer("/", SiteAnswers.BrokenOff($"{Pages.Article}<script src='/seen.js'></script>", seen.Task));

        // Act
        var load = () => LoadInTimeAsync(RequestFor(host, way, hasActions));

        // Assert
        var error = await load.Assert.FailsWithAsync(ErrorCode.ConnectionFailed);
        error.Message.Should().Be($"The connection to {host.Name} ended before the page was complete");
    }

    [Theory]
    [InlineData("http")]
    [InlineData("https")]
    [InlineData("https over HTTP/1.1")]
    public async Task Given_Answers_That_Break_Off_At_Once_Each_Request_Fails(string way)
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.BrokenOff(Pages.Article, Task.CompletedTask));
        var loads = Enumerable
            .Range(0, 12)
            .Select(_ => Record.ExceptionAsync(() => LoadInTimeAsync(RequestFor(host, way, hasActions: true)))
            .AsTask());

        // Act
        var failures = await Task.WhenAll(loads);

        // Assert
        failures.Select(failure => (failure as CrawlstoneException)?.Error.Code).Should().AllBeEquivalentTo(
            ErrorCode.ConnectionFailed);
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("<script src=/silent></script>", false)]
    public async Task Given_A_Page_Whose_Rest_Never_Comes_It_Is_Read_As_Unfinished(string last, bool hasActions)
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/silent", SiteAnswers.Silent())
            .Answer("/", Unfinished(Pages.Article + last));

        // Act
        var page = await LoadInTimeAsync(RequestFor(host, "http", hasActions));

        // Assert
        page.IsUnfinished.Should().BeTrue();
        TextOf(page).Should().Contain(Pages.Article);
    }

    [Fact]
    public async Task Given_A_Page_That_Stops_Its_Own_Loading_It_Is_Read()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", Unfinished($"{Pages.Article}<script>setTimeout(stop, 700)</script>"));

        // Act
        var page = await LoadInTimeAsync(PageAt(host.Url("/")));

        // Assert
        page.IsUnfinished.Should().BeFalse();
        TextOf(page).Should().Contain(Pages.Article);
    }

    [Fact]
    public async Task Given_A_Page_Written_Anew_And_Never_Closed_It_Is_Read_Without_A_Wait()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(
            $"<script>onload = () => setTimeout(() => document.write('<h1>{Pages.Title}</h1>' + '{Pages.Notice} '.repeat(9)))</script>"));

        // Act
        var page = await LoadInTimeAsync(PageAt(host.Url("/")));

        // Assert
        page.IsUnfinished.Should().BeFalse();
        TextOf(page).Should().Contain($"<h1>{Pages.Title}</h1>");
    }

    private static RequestDelegate Unfinished(string html) =>
        SiteAnswers.Unfinished(html, new TaskCompletionSource().Task);

    private static FetchRequest RequestFor(SiteHost host, string way, bool hasActions)
    {
        var url = way switch
        {
            "http" => host.Url("/"),
            "https" => host.SecureUrl("/"),
            _ => host.OldSecureUrl("/")
        };

        PageAction[] actions = hasActions ? [new WaitAction { Milliseconds = 1 }] : [];

        return PageAt(url, needs => needs with { Actions = actions }) with
        {
            SkipTls = true
        };
    }
}
