using Flint.Features.Fetching;
using Flint.Infrastructure.Errors;
using Flint.Tests.Features.Fetching.Browsing.Support;
using Flint.Tests.Features.Fetching.Support;
using Flint.Tests.Testing.Assertions;
using Flint.Tests.Testing.Site;

namespace Flint.Tests.Features.Fetching.Browsing;

public class PageRefreshTests(BrowserFixture fixture) : LimitedTestBase(fixture)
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

    // Longer than such a page takes, shorter than a next one is waited for
    [Theory]
    [InlineData("0;url=#prices")]
    [InlineData("0;url=tel:123")]
    public async Task Given_A_Refresh_At_Once_That_Leads_To_No_Page_Nobody_Waits_For_One(string content)
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(
            $"""
            <meta http-equiv=refresh content="{content}"><h1 id=prices>{Pages.Title}</h1>{Pages.Article}
            <script>setTimeout(() => navigator.sendBeacon('/late'), 7000)</script>
            """));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        page.IsUnfinished.Should().BeFalse();
        host.Paths.Should().NotContain("/late");
        TextOf(page).Should().Contain(Pages.Title);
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
    [InlineData(2, "application/zip", 200)]
    [InlineData(2, "text/html", 204)]
    [InlineData(0, "application/zip", 200)]
    [InlineData(0, "text/html", 204)]
    public async Task Given_A_Refresh_That_Brings_No_Page_The_First_One_Is_Read(int seconds, string type, int status)
    {
        // Arrange
        var never = new TaskCompletionSource();
        var host = Site.NewHost()
            .Answer("/poll", SiteAnswers.HeadersOf("text/plain", never.Task))
            .Answer("/file", status is 204 ? SiteAnswers.Status(204) : SiteAnswers.Bytes([80, 75, 3, 4], type))
            .Answer("/", SiteAnswers.Html(
                $"<meta http-equiv=refresh content='{seconds};url=/file'>{Pages.Page}<script>fetch('/poll')</script>"));

        // Act
        var page = await LoadInTimeAsync(PageAt(host.Url("/")));

        // Assert
        page.IsUnfinished.Should().BeFalse();
        TextOf(page).Should().Contain(Pages.Title);
        host.Paths.Should().Contain("/file");
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(1, true)]
    [InlineData(0, true)]
    public async Task Given_A_Next_Page_That_Never_Comes_The_First_Is_Read_As_Unfinished(int seconds, bool hasActions)
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/next", SiteAnswers.Silent())
            .Answer("/", SiteAnswers.Html($"<meta http-equiv=refresh content='{seconds};url=/next'>{Pages.Article}"));

        PageAction[] actions = hasActions ? [new WaitAction { Milliseconds = 1 }] : [];

        // Act
        var page = await LoadInTimeAsync(PageAt(host.Url("/"), needs => needs with { Actions = actions }));

        // Assert
        page.FinalUrl.Should().Be(host.Url("/"));
        page.IsUnfinished.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Refresh_At_Once_The_One_Of_The_Next_Page_Is_Not_Followed()
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/third", SiteAnswers.Html(Pages.Page))
            .Answer("/", SiteAnswers.Html($"<meta http-equiv=refresh content='0;url=/next'>{Pages.Article}"))
            .Answer("/next", SiteAnswers.Html($"<meta http-equiv=refresh content='4;url=/third'>{Pages.Article}"));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        page.IsUnfinished.Should().BeFalse();
        page.FinalUrl.Should().Be(host.Url("/next"));
    }

    [Fact]
    public async Task Given_A_Refresh_To_An_App_That_Answers_Late_Its_Text_Has_The_Time_Of_Any_Page()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var loaded = new TaskCompletionSource();
        var first =
            $"""
            <meta http-equiv=refresh content='0;url=/app'>{Pages.Article}<script async src=/last.js></script>
            <script>setTimeout(() => fetch('/load'), 700); setTimeout(() => fetch('/open'), 4500)</script>
            """;

        var app = Scripted($"setTimeout(() => document.querySelector('#app').innerHTML = '<p>{Pages.Notice}</p>', 1500);");
        var host = Site.NewHost()
            .Answer("/open", SiteAnswers.Opens(gate))
            .Answer("/load", SiteAnswers.Opens(loaded))
            .Answer("/last.js", SiteAnswers.Held(loaded.Task, SiteAnswers.Text("", "text/javascript")))
            .Answer("/app", SiteAnswers.Held(gate.Task, SiteAnswers.Html(app)))
            .Answer("/", SiteAnswers.Html(first));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        TextOf(page).Should().Contain($"<p>{Pages.Notice}</p>");
        page.IsUnfinished.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Load_That_Never_Ends_The_Page_That_Only_Leads_On_Is_Unfinished()
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/silent.js", SiteAnswers.Silent())
            .Answer("/", SiteAnswers.Html(
                $"<meta http-equiv=refresh content='1;url=/next'>{Pages.Article}<script async src=/silent.js></script>"));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        page.IsUnfinished.Should().BeTrue();
        host.Paths.Should().NotContain("/next");
    }

    [Fact]
    public async Task Given_A_Next_Page_That_Never_Rests_It_Is_Read_Before_The_Time_Is_Over()
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html($"<meta http-equiv=refresh content='2;url=/app'>{Pages.Article}"))
            .Answer("/app", SiteAnswers.Html(Scripted("setInterval(() => fetch('/poll'), 50)")));

        var request = PageAt(host.Url("/")) with
        {
            Timeout = TimeSpan.FromSeconds(6)
        };

        // Act
        var page = await LoadAsync(request).WaitAsync(request.Timeout, TimeProvider.System, Ct);

        // Assert
        page.IsUnfinished.Should().BeTrue();
        page.FinalUrl.Should().Be(host.Url("/app"));
    }

    // Chrome follows a refresh itself, but not before all has loaded: the silent script keeps the page where it is
    [Fact]
    public async Task Given_A_Refresh_Of_Megabytes_It_Is_Left_In_The_Page()
    {
        // Arrange
        var host = Site.NewHost().Answer("/silent.js", SiteAnswers.Silent()).Answer("/", SiteAnswers.Html(
            $$"""
            {{Pages.Article}}<script async src=/silent.js></script><script>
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
        page.IsUnfinished.Should().BeFalse();
        TextOf(page).Should().Contain(Pages.Article);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("0;url=")]
    [InlineData("0;url=/")]
    public async Task Given_A_Page_That_Brings_Itself_Again_For_Ever_It_Is_Read_All_The_Same(string content)
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html($"<meta http-equiv=refresh content='{content}'>{Pages.Page}"));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        page.IsUnfinished.Should().BeFalse();
        TextOf(page).Should().Contain(Pages.Title);
        host.Paths.Should().Equal("/robots.txt", "/", "/");
    }

    // As one that says "please wait" until its site has done the work
    [Fact]
    public async Task Given_A_Page_That_Asks_Its_Site_Every_Second_The_Awaited_Element_Comes()
    {
        // Arrange
        var visits = 0;
        var host = Site.NewHost().Answer("/", context =>
        {
            var html = Interlocked.Increment(ref visits) < 4
                ? "<meta http-equiv=refresh content='1'><p>Bitte warten"
                : $"<div id=done>{Pages.Page}</div>";

            return SiteAnswers.Html(html)(context);
        });

        var request = PageAt(host.Url("/"), needs => needs with { WaitSelector = "#done" });

        // Act
        var page = await LoadAsync(request);

        // Assert
        TextOf(page).Should().Contain(Pages.Title);
    }

    [Fact]
    public async Task Given_A_Page_That_Brings_Itself_Again_With_A_Cookie_The_Second_One_Is_Read()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", context =>
        {
            var isKnown = context.Request.Cookies.ContainsKey("seen");
            context.Response.Cookies.Append("seen", "1");
            var html = isKnown ? Pages.Page : "<meta http-equiv=refresh content='0'>";

            return SiteAnswers.Html(html)(context);
        });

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
