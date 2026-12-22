using Flint.Infrastructure.Errors;
using Flint.Tests.Features.Fetching.Support;
using Flint.Tests.Testing.Assertions;
using Flint.Tests.Testing.Site;

namespace Flint.Tests.Features.Fetching.Browsing;

public class PageRefreshTests(BrowserFixture fixture) : BrowserTestBase(fixture)
{
    [Theory]
    [InlineData("0;url=/next")]
    [InlineData("2; URL='/next'")]
    public async Task Given_A_Refresh_Within_Five_Seconds_The_Next_Page_Is_Read(string content)
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html($"<meta http-equiv=Refresh content=\"{content}\">{Pages.Article}"))
            .Answer("/next", SiteAnswers.Html("<h1>The next page</h1>"));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        TextOf(page).Should().Contain("The next page");
        page.FinalUrl.Should().Be(host.Url("/next"));
    }

    [Theory]
    [InlineData("300;url=/next")]
    [InlineData("1")]
    [InlineData("1;url=/")]
    [InlineData("1;url=mailto:a@b.example")]
    public async Task Given_Another_Refresh_The_Page_Itself_Comes_Back(string content)
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html($"<meta http-equiv=refresh content=\"{content}\">{Pages.Page}"));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        TextOf(page).Should().Contain(Pages.Title);
        host.Paths.Should().NotContain("/next");
    }

    [Fact]
    public async Task Given_Refreshes_In_A_Circle_Only_The_First_Is_Waited_For()
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html($"<meta http-equiv=refresh content='1;url=/next'>{Pages.Article}"))
            .Answer("/next", SiteAnswers.Html($"<meta http-equiv=refresh content='4;url=/'><h1>Next</h1>{Pages.Article}"));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        page.FinalUrl.Should().Be(host.Url("/next"));
    }

    [Fact]
    public async Task Given_A_Refresh_Into_The_Network_The_Request_Fails()
    {
        // Arrange
        var inside = new UriBuilder("http", "127.0.0.1", Site.Port, "/refreshed").Uri;
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(
            $"<meta http-equiv=refresh content='1;url={inside}'>{Pages.Article}"));

        // Act
        await Loading(PageAt(host.Url("/"))).Assert.FailsWithAsync(ErrorCode.BlockedAddress);

        // Assert
        Site.Requests.Should().NotContain(request => request.Path == inside.AbsolutePath);
    }
}
