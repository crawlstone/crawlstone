using Flint.Features.Fetching;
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
    public async Task Given_A_Refresh_To_An_App_Its_Text_Has_The_Time_Of_Any_Page()
    {
        // Arrange
        var app = Scripted($"setTimeout(() => document.querySelector('#app').innerHTML = '<p>{Pages.Notice}</p>', 1500);");
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html($"<meta http-equiv=refresh content='5;url=/app'>{Pages.Article}"))
            .Answer("/app", SiteAnswers.Html(app));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        TextOf(page).Should().Contain($"<p>{Pages.Notice}</p>");
        page.IsUnfinished.Should().BeFalse();
    }

    [Theory]
    [InlineData("application/zip", 200)]
    [InlineData("text/html", 204)]
    public async Task Given_A_Refresh_That_Brings_No_Page_The_First_One_Is_Read(string contentType, int status)
    {
        // Arrange
        var never = new TaskCompletionSource();
        var host = Site.NewHost()
            .Answer("/poll", SiteAnswers.HeadersOf("text/plain", never.Task))
            .Answer("/file", status is 204 ? SiteAnswers.Status(204) : SiteAnswers.Bytes([80, 75, 3, 4], contentType))
            .Answer("/", SiteAnswers.Html(
                $"<meta http-equiv=refresh content='2;url=/file'>{Pages.Page}<script>fetch('/poll')</script>"));

        // Act
        var loading = LoadAsync(PageAt(host.Url("/")));
        var page = await loading.WaitAsync(Timeouts.Render, TimeProvider.System, Ct);

        // Assert
        TextOf(page).Should().Contain(Pages.Title);
        host.Paths.Should().Contain("/file");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_Next_Page_That_Never_Comes_The_First_One_Is_Read_As_Unfinished(bool hasActions)
    {
        // Arrange
        var never = new TaskCompletionSource();
        var host = Site.NewHost()
            .Answer("/next", SiteAnswers.Held(never.Task, SiteAnswers.Html(Pages.Page)))
            .Answer("/", SiteAnswers.Html($"<meta http-equiv=refresh content='1;url=/next'>{Pages.Article}"));

        PageAction[] actions = hasActions ? [new WaitAction { Milliseconds = 1 }] : [];
        var request = PageAt(host.Url("/"), needs => needs with { Actions = actions }) with
        {
            Timeout = Timeouts.Render
        };

        // Act
        var page = await LoadAsync(request);

        // Assert
        page.FinalUrl.Should().Be(host.Url("/"));
        page.IsUnfinished.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Refresh_Of_Megabytes_It_Is_Left_In_The_Page()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(
            $$"""
            {{Pages.Page}}<script>
              const meta = document.createElement('meta');
              meta.content = '1;url=/next?' + 'x'.repeat(5e5);
              meta.httpEquiv = 'refresh-later';
              document.head.append(meta);
              meta.setAttribute('http-equiv', 'refresh');
            </script>
            """));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        TextOf(page).Should().Contain(Pages.Title);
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
