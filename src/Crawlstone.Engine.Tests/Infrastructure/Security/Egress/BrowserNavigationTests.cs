using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Infrastructure.Security.Egress.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Security;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Egress;

// Where the page itself goes, in Chrome
public class BrowserNavigationTests(BrowserFixture fixture) : BrowserTestBase(fixture)
{
    [Theory]
    [InlineData("navigation")]
    [InlineData("redirect")]
    public async Task Given_Every_Address_Inside_The_Network_The_Page_Itself_Gets_To_None(string way)
    {
        // Arrange
        var inside = Site.AllInside(way);
        var starts = way is "redirect" ? Site.NewHost().RedirectingTo(inside) : inside;
        foreach (var start in starts)
        {
            await Fixture.KnowRobotsOfAsync(start, Ct);
        }

        // Act
        var codes = await Task.WhenAll(starts.Select(CodeOfAsync));

        // Assert
        Site.Reached(way).Should().BeEmpty();
        codes.Should().HaveCount(RefusedHosts.All.Count);
        codes.Should().OnlyContain(code => code == ErrorCode.BlockedAddress);
    }

    [Fact]
    public async Task Given_A_Name_That_Turned_Private_Since_Its_Robots_Txt_The_Page_Is_Not_Loaded()
    {
        // Arrange
        const string name = "turned.example";
        var inside = Site.InsideAt(name, "page");
        Site.Resolver.AnswerPrivate(name);
        await Fixture.KnowRobotsOfAsync(inside, Ct);

        // Act
        await Loading(PageAt(inside)).Assert.ThrowsAsync<CrawlstoneException>();

        // Assert
        Site.IsReached(inside).Should().BeFalse();
        Site.Resolver.CountOf(name).Should().Be(1);
    }

    [Fact]
    public async Task Given_A_Name_The_Gateway_Refuses_The_Caller_Learns_That_Its_Address_Is_Blocked()
    {
        // Arrange
        const string name = "refused.example";
        var inside = Site.InsideAt(name, "page");
        Site.Resolver.AnswerPrivate(name);
        await Fixture.KnowRobotsOfAsync(inside, Ct);

        // Act & Assert
        await Loading(PageAt(inside)).Assert.FailsWithAsync(ErrorCode.BlockedAddress);
    }

    [Fact]
    public async Task Given_A_Name_Without_An_Address_The_Caller_Learns_That()
    {
        // Arrange
        var unknown = Site.InsideAt("nowhere.example", "page");
        await Fixture.KnowRobotsOfAsync(unknown, Ct);

        // Act & Assert
        await Loading(PageAt(unknown)).Assert.FailsWithAsync(ErrorCode.DnsFailed);
    }

    [Theory]
    [InlineData("redirect")]
    [InlineData("script")]
    public async Task Given_A_Way_To_A_Name_That_Turns_Private_After_Its_Check_It_Is_Not_Reached(string way)
    {
        // Arrange
        var name = $"turning-{way}.example";
        var inside = Site.InsideAt(name, "page");
        var start = Site.NewHost().Answer("/", way is "redirect"
            ? SiteAnswers.Redirect(inside)
            : SiteAnswers.Html($"<script>location = '{inside}'</script>"));
        Site.Resolver.AnswerPrivate(name, afterPublic: 1);
        await Fixture.KnowRobotsOfAsync(inside, Ct);

        // Act
        await Loading(PageAt(start.Url("/"))).Assert.ThrowsAsync<CrawlstoneException>();

        // Assert
        Site.IsReached(inside).Should().BeFalse();
        Site.Resolver.CountOf(name).Should().Be(2);
    }

    [Theory]
    [InlineData("file:///etc/passwd")]
    [InlineData("chrome://version")]
    [InlineData("view-source:file:///etc/passwd")]
    [InlineData("view-source:http://shop.test/")]
    public async Task Given_An_Address_Of_Chrome_Or_The_Machine_A_Fetch_In_The_Browser_Is_Refused(string address)
    {
        // Arrange
        var fetcher = Host.Services.GetRequiredService<IPageFetcher>();
        var request = PageAt(new Uri(address), needs => needs with { Mode = BrowserMode.Always });
        var fetch = () => fetcher.FetchAsync(request, Ct) as Task;

        // Act & Assert
        await fetch.Assert.FailsWithAsync(ErrorCode.BlockedAddress);
    }

    // Why the page didn't come, or null for one that did
    private async Task<ErrorCode?> CodeOfAsync(Uri url)
    {
        try
        {
            await LoadAsync(PageAt(url));
            return null;
        }
        catch (CrawlstoneException exception)
        {
            return exception.Error.Code;
        }
    }
}
