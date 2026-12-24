using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Features.Fetching.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Features.Fetching.Browsing;

public class BrowserRungTests(BrowserFixture fixture) : BrowserTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Page_Filled_By_Its_Script_The_Text_Is_There()
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/data", SiteAnswers.Text(Pages.Article))
            .Answer("/", SiteAnswers.Html(Scripted(
                """
                setTimeout(async () => {
                  document.querySelector('#app').innerHTML = await (await fetch('/data')).text();
                }, 300);
                """)));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        page.IsRendered.Should().BeTrue();
        page.StatusCode.Should().Be(200);
        page.FinalUrl.Should().Be(host.Url("/"));
        page.ContentType.Should().Be("text/html; charset=utf-8");
        TextOf(page).Should().Contain(Pages.Article);
        TextOf(page).Should().StartWith("<!DOCTYPE html>");
    }

    [Fact]
    public async Task Given_Data_That_Takes_Longer_Than_The_Quiet_Time_It_Is_Waited_For()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var host = Site.NewHost()
            .Answer("/open", SiteAnswers.Opens(gate))
            .Answer("/data", SiteAnswers.Held(gate.Task, SiteAnswers.Text(Pages.Article)))
            .Answer("/", SiteAnswers.Html(Scripted(
                """
                fetch('/data').then(r => r.text()).then(t => document.querySelector('#app').innerHTML = t);
                setTimeout(() => navigator.sendBeacon('/open'), 1200);
                """)));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        TextOf(page).Should().Contain(Pages.Article);
    }

    [Fact]
    public async Task Given_A_Page_That_Never_Rests_It_Is_Taken_As_It_Stands()
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/tick", SiteAnswers.Status(204))
            .Answer("/", SiteAnswers.Html(
                $"<body>{Pages.Article}<script>setInterval(() => fetch('/tick'), 50)</script></body>"));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        TextOf(page).Should().Contain(Pages.Article);
        host.Paths.Should().HaveCountGreaterThan(5);
    }

    [Fact]
    public async Task Given_A_Selector_The_Page_Is_Read_Once_It_Shows()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Scripted(
            "setTimeout(() => document.querySelector('#app').innerHTML = '<p class=late>Late</p>', 1200);")));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/"), needs => needs with { WaitSelector = "p.late" }));

        // Assert
        TextOf(page).Should().Contain("<p class=\"late\">Late</p>");
    }

    [Fact]
    public async Task Given_A_Wait_The_Page_Has_That_Much_Longer()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Scripted(
            "setTimeout(() => document.querySelector('#app').textContent = 'Late', 1000);")));

        // Act
        var page = await LoadAsync(PageAt(
            host.Url("/"), needs => needs with { Wait = TimeSpan.FromMilliseconds(1500) }));

        // Assert
        TextOf(page).Should().Contain(">Late</main>");
    }

    [Fact]
    public async Task Given_A_Selector_That_Is_No_Css_The_Request_Is_Refused()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var request = PageAt(host.Url("/"), needs => needs with { WaitSelector = "p[[" });

        // Act & Assert
        await Loading(request).Assert.FailsWithAsync(ErrorCode.InvalidRequest);
    }

    [Fact]
    public async Task Given_Shadow_Roots_And_Frames_Of_The_Site_Their_Text_Stands_In_Place()
    {
        // Arrange
        var other = Site.NewHost().Answer("/", SiteAnswers.Html("<p>Of a stranger</p>"));
        var host = Site.NewHost()
            .Answer("/frame", SiteAnswers.Html("<p>In the frame <a href=\"next\">on</a></p>"))
            .Answer("/", SiteAnswers.Html(
                $$"""
                <body><x-card><b>Slotted</b></x-card>
                <iframe src="/frame" width="300" height="100"></iframe>
                <iframe src="{{other.Url("/")}}" width="300" height="100"></iframe>
                <noscript><i>No script</i></noscript>
                <script>
                  document.querySelector('x-card').attachShadow({ mode: 'open' }).innerHTML =
                    '<h2>From the shadow</h2><slot></slot>';
                </script></body>
                """));

        // Act
        var page = TextOf(await LoadAsync(PageAt(host.Url("/"))));

        // Assert
        page.Should().Contain("<x-card><h2>From the shadow</h2><slot><b>Slotted</b></slot></x-card>");
        page.Should().Contain($"<div><p>In the frame <a href=\"{host.Url("/next")}\">on</a></p></div>");
        page.Should().Contain("<noscript><i>No script</i></noscript>");
        page.Should().NotContain("Of a stranger");
    }

    [Fact]
    public async Task Given_Scripts_That_Break_The_Language_The_Page_Is_Read_All_The_Same()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Scripted(
            $$"""
            document.querySelector('#app').innerHTML = `{{Pages.Article}}`;
            Array.prototype.some = Element.prototype.getBoundingClientRect = () => { throw 'broken'; };
            Object.defineProperty(document, 'documentElement', { get: () => null });
            """)));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        TextOf(page).Should().Contain(Pages.Article);
    }

    [Fact]
    public async Task Given_A_Page_That_Moves_On_By_Script_The_Last_One_Counts()
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html("<script>location = '/next'</script>"))
            .Answer("/next", SiteAnswers.Html(Pages.Page, 404));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        page.StatusCode.Should().Be(404);
        page.FinalUrl.Should().Be(host.Url("/next"));
        page.RequestedUrl.Should().Be(host.Url("/"));
        TextOf(page).Should().Contain(Pages.Title);
    }

    [Theory]
    [InlineData("/none")]
    [InlineData("/file")]
    public async Task Given_A_Script_That_Leads_To_No_Page_The_Text_That_Stands_Counts(string address)
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/none", SiteAnswers.Status(204))
            .Answer("/file", SiteAnswers.Bytes([1, 2, 3], "application/octet-stream"))
            .Answer("/", SiteAnswers.Html($"<body>{Pages.Article}<script>location = '{address}'</script></body>"));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        page.StatusCode.Should().Be(200);
        page.FinalUrl.Should().Be(host.Url("/"));
        TextOf(page).Should().Contain(Pages.Article);
    }

    [Fact]
    public async Task Given_Dialogs_Popups_And_A_Farewell_The_Page_Loads_On()
    {
        // Arrange
        var popup = Site.NewHost();
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Scripted(
            $"""
            addEventListener('beforeunload', event => event.preventDefault());
            alert('Hello'); const sure = confirm('Sure?'); prompt('Name?');
            open('{popup.Url("/")}');
            document.querySelector('#app').textContent = 'Sure: ' + sure;
            """)));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        TextOf(page).Should().Contain("Sure: false");
    }

    [Fact]
    public async Task Given_Json_It_Comes_As_The_Site_Sent_It()
    {
        // Arrange
        const string json = "{\"price\": 12}";
        var host = Site.NewHost().Answer("/", SiteAnswers.Text(json, "application/json"));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        TextOf(page).Should().Be(json);
        page.IsRendered.Should().BeFalse();
        page.ContentType.Should().Be("application/json");
    }

    [Fact]
    public async Task Given_No_Content_The_Page_Is_Empty()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Status(204));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        page.Body.Should().BeEmpty();
        page.StatusCode.Should().Be(204);
        page.FinalUrl.Should().Be(host.Url("/"));
    }

    [Fact]
    public async Task Given_A_Picture_The_Address_Is_Refused_As_No_Page()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Bytes([1, 2, 3], "image/png"));

        // Act & Assert
        await Loading(PageAt(host.Url("/"))).Assert.FailsWithAsync(ErrorCode.Unprocessable);
    }

    [Fact]
    public async Task Given_A_Page_Over_The_Limit_It_Is_Refused()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Scripted(
            $"document.querySelector('#app').textContent = 'x'.repeat({BrowserFixture.MaxBodyMegabytes} * 1024 * 1024);")));

        // Act & Assert
        await Loading(PageAt(host.Url("/"))).Assert.FailsWithAsync(ErrorCode.TooLarge);
    }

    [Fact]
    public async Task Given_A_Phone_The_Page_Sees_One()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Scripted(
            "document.querySelector('#app').textContent = `${innerWidth} ${navigator.maxTouchPoints > 0}`;")
            .Replace("<head>", "<head><meta name=viewport content='width=device-width'>")));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/"), needs => needs with { Mobile = true }));

        // Assert
        TextOf(page).Should().Contain(">412 true<");
        host.Requests[^1].Header("User-Agent").Should().Contain("Android");
    }

    [Fact]
    public async Task Given_Too_Many_Requests_The_Host_Is_Left_Alone_As_Long_As_It_Asks()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page, 429).With("Retry-After", "1"));

        // Act
        await LoadAsync(PageAt(host.Url("/")));
        await LoadAsync(PageAt(host.Url("/")));
        var starts = host.Requests.Where(request => request.Path == "/").Select(request => request.At).ToList();

        // Assert
        TimeProvider.System.GetElapsedTime(starts[0], starts[1]).Should().BeGreaterThan(TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task Given_More_Elements_Than_A_Click_On_All_Reaches_A_Hundred_Are_Clicked()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(ActionPage.Counting));
        var click = new ClickAction { Selector = ".count", All = true };

        // Act
        var page = await LoadAsync(PageAt(host.Url("/"), needs => needs with { Actions = [click] }));

        // Assert
        TextOf(page).Should().Contain("<p id=\"count\">100</p>");
    }

    [Fact]
    public async Task Given_Results_That_Fit_Alone_But_Not_Together_The_Page_Is_Refused()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var script = new ScriptAction { Source = "'x'.repeat(600000)" };
        var alone = PageAt(host.Url("/"), needs => needs with { Actions = [script] });
        var together = PageAt(host.Url("/"), needs => needs with { Actions = [script, script] });

        // Act
        var page = await LoadAsync(alone);

        // Assert
        page.Actions!.Scripts.Should().ContainSingle();
        await Loading(together).Assert.FailsWithAsync(ErrorCode.TooLarge);
    }
}
