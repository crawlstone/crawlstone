using Flint.Infrastructure.Errors;
using Flint.Features.Fetching;
using Flint.Tests.Features.Fetching.Browsing.Support;
using Flint.Tests.Features.Fetching.Support;
using Flint.Tests.Testing.Assertions;
using Flint.Tests.Testing.Site;

namespace Flint.Tests.Features.Fetching.Browsing;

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
        failures.Select(failure => (failure as FlintException)?.Error.Code).Should().AllBeEquivalentTo(
            ErrorCode.ConnectionFailed);
    }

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
