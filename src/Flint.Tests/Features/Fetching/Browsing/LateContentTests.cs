using System.Text;
using Flint.Features.Fetching;
using Flint.Tests.Features.Fetching.Support;
using Flint.Tests.Testing.Site;

namespace Flint.Tests.Features.Fetching.Browsing;

// Pages whose script writes without a request, so nothing but the page itself says that more will come
public class LateContentTests(BrowserFixture fixture) : BrowserTestBase(fixture)
{
    private const string Logo = "<svg width=\"40\" height=\"40\"><circle r=\"10\"/></svg>";

    private const string Spinner =
        "<style>@keyframes turn { to { rotate: 360deg } } i { display: block; animation: turn 1s infinite }</style><i></i>";

    [Theory]
    [InlineData("<div id=\"root\"></div>")]
    [InlineData("<div id=\"root\"></div>" + Logo)]
    [InlineData("<div id=\"root\"></div><p>Loading, please wait</p>")]
    [InlineData("<div id=\"root\"></div><h1>Shop</h1><a href=\"/\">Home</a>")]
    [InlineData("<main id=\"content\">Einen Moment noch</main>")]
    [InlineData("<h1>Shop</h1><main aria-busy=\"true\"></main>")]
    [InlineData("<h1>Shop</h1><progress></progress>")]
    [InlineData("<h1>Shop</h1>" + Spinner)]
    [InlineData("<h1>Shop</h1><svg width=\"40\" height=\"40\"><circle r=\"9\"><animate attributeName=\"r\" to=\"5\" "
        + "dur=\"1s\" repeatCount=\"indefinite\"/></circle></svg>")]
    public async Task Given_A_Page_That_Still_Waits_For_Its_Script_What_It_Writes_Is_There(string body)
    {
        // Act
        var page = await LoadAsync(PageAt(Late(body, 1_500)));

        // Assert
        TextOf(page).Should().Contain(Pages.Article);
        page.IsUnfinished.Should().BeFalse();
    }

    [Fact]
    public async Task Given_Text_That_Comes_In_Parts_All_Of_It_Is_There()
    {
        // Arrange
        var url = PageWith($$"""
            <div id="root"></div>
            <script>
              const add = html => root.insertAdjacentHTML('beforeend', html);
              setTimeout(() => add({{Written(Pages.Article)}}), 1400);
              setTimeout(() => add({{Written(Pages.Notice)}}), 1700);
            </script>
            """);

        // Act
        var page = await LoadAsync(PageAt(url));

        // Assert
        TextOf(page).Should().Contain(Pages.Article + Pages.Notice);
    }

    [Theory]
    [InlineData("<h1>Login</h1><form><input name=\"user\"><button>Go</button></form>")]
    [InlineData("<div id=\"root\"><h2>Counter</h2><button>0</button></div>")]
    [InlineData("<div id=\"root\"></div><script>root.innerHTML = '<a href=\"/next\">Next</a>'</script>")]
    [InlineData("<h1>Shop</h1><div style=\"opacity: 0\">" + Spinner + "</div>")]
    [InlineData("<canvas width=\"800\" height=\"600\"></canvas>")]
    [InlineData("<app-shop><template shadowrootmode=\"open\"><h1>Shop</h1></template></app-shop>")]
    [InlineData("<h1>Shop</h1><div id=\"app\" style=\"display: none\"></div>")]
    [InlineData("<h1>Shop</h1><math><script></script></math>")]
    [InlineData("<iframe srcdoc=\"<h1>Shop</h1>\"></iframe>")]
    public async Task Given_A_Short_Page_That_Is_Finished_It_Is_Not_Waited_For(string body)
    {
        // Act
        var page = await LoadAsync(PageAt(Late(body, 3_000)));

        // Assert
        TextOf(page).Should().NotContain(Pages.Article);
        page.IsUnfinished.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Page_That_Never_Fills_It_Is_Taken_Unfinished()
    {
        // Act
        var page = await LoadAsync(PageAt(Late("<div id=\"root\"></div>" + Logo, 60_000)));

        // Assert
        page.IsUnfinished.Should().BeTrue();
    }

    [Fact]
    public async Task Given_An_Ornament_That_Never_Rests_Beside_The_Content_The_Page_Is_Finished()
    {
        // Act
        var page = await LoadAsync(PageAt(Late("<h1>Shop</h1><a href=\"/\">Home</a>" + Spinner, 60_000)));

        // Assert
        page.IsUnfinished.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Short_Timeout_The_Page_Is_Read_Before_It_Is_Over()
    {
        // Arrange
        var request = PageAt(Late("<div id=\"root\"></div>", 3_000)) with
        {
            Timeout = TimeSpan.FromSeconds(4)
        };

        // Act
        var page = await LoadAsync(request);

        // Assert
        TextOf(page).Should().NotContain(Pages.Article);
        page.IsUnfinished.Should().BeTrue();
    }

    [Fact]
    public async Task Given_Actions_On_A_Page_That_Never_Fills_It_Is_Taken_Unfinished()
    {
        // Arrange
        var action = new WaitAction { Milliseconds = 1 };

        // Act
        var page = await LoadAsync(PageAt(
            Late("<div id=\"root\"></div>", 60_000), needs => needs with { Actions = [action] }));

        // Assert
        page.IsUnfinished.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Sentence_That_Stays_All_There_Is_It_Is_The_Page()
    {
        // Act
        var page = await LoadAsync(PageAt(Late("<p>You are unsubscribed.</p>", 60_000)));

        // Assert
        page.IsUnfinished.Should().BeFalse();
    }

    [Fact]
    public async Task Given_An_Empty_Page_Whose_Ticking_Never_Ends_It_Is_Taken_Unfinished()
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/tick", SiteAnswers.Status(204))
            .Answer("/", SiteAnswers.Html(Scripted("setInterval(() => fetch('/tick'), 50)")));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        page.IsUnfinished.Should().BeTrue();
    }

    [Fact]
    public async Task Given_An_Empty_Page_Without_A_Script_It_Is_Finished()
    {
        // Act
        var page = await LoadAsync(PageAt(PageWith("<div id=\"root\"></div>")));

        // Assert
        page.IsUnfinished.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Selector_That_Shows_The_Rest_Of_The_Page_Is_Not_Waited_For()
    {
        // Arrange
        var url = Late("<div id=\"root\"></div><i class=\"ready\">!</i>", 3_000);

        // Act
        var page = await LoadAsync(PageAt(url, needs => needs with { WaitSelector = ".ready" }));

        // Assert
        TextOf(page).Should().NotContain(Pages.Article);
        page.IsUnfinished.Should().BeFalse();
    }

    private Uri Late(string body, int milliseconds) =>
        PageWith($$"""
            {{body}}
            <script>
              const write = () => document.body.insertAdjacentHTML('beforeend', {{Written(Pages.Article)}});
              setTimeout(write, {{milliseconds}});
            </script>
            """);

    // So that the page's source doesn't hold what the page shows
    private static string Written(string html) => $"atob('{Convert.ToBase64String(Encoding.UTF8.GetBytes(html))}')";

    private Uri PageWith(string body) =>
        Site.NewHost()
            .Answer("/", SiteAnswers.Html($"<!doctype html><html><body>{body}</body></html>"))
            .Url("/");
}
