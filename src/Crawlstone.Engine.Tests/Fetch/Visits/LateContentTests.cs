using System.Text;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Fetch.Visits;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Options;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Fetch.Visits;

// Pages whose script writes without a request, so nothing but the page itself says that more will come
public class LateContentTests(BrowserFixture fixture) : BrowserTestBase(fixture)
{
    private const string Logo = "<svg width=\"40\" height=\"40\"><circle r=\"10\"/></svg>";

    private const string Spinner =
        "<style>@keyframes turn { to { rotate: 360deg } } i { display: block; animation: turn 1s infinite }</style><i></i>";

    // A picture as large as the window that shows nothing
    private const string Veil =
        "<img width=\"1366\" height=\"700\" alt=\"\" src=\"data:image/svg+xml;utf8,"
        + "<svg xmlns='http://www.w3.org/2000/svg' width='1366' height='700'/>\">";

    private const string Boxes =
        "<style>b { display: block; width: 300px; height: 20px; margin: 9px; background: #ddd }</style><b></b><b></b><b></b>";

    // Longer than what counts as a short page
    private const string Imprint =
        "Muster GmbH, Beispielstraße 12, 5020 Salzburg. Firmenbuch und Umsatzsteuer stehen im Impressum, das wir gerne "
        + "zusenden. Wir verwenden Cookies, damit die Seite funktioniert, und solche, die uns sagen, was gelesen wird.";

    private static string Links { get; } =
        string.Concat(Enumerable.Range(1, 30).Select(number => $"<a href=\"/{number}\">Abteilung {number}</a> "));

    [Theory]
    [InlineData("<div id=\"root\"></div>")]
    [InlineData("<div id=\"root\"></div>" + Logo)]
    [InlineData("<div id=\"root\"></div><p>Loading, please wait</p>")]
    [InlineData("<div id=\"root\"></div><h1>Shop</h1><a href=\"/\">Home</a>")]
    [InlineData(Veil + "<div id=\"__nuxt\"><div>Loading...</div></div>")]
    [InlineData("<nav><a href=\"/\">Home</a></nav><main>Loading\n            this page\n            for you\n"
        + "            in a moment\n            please wait\n            a little</main>")]
    [InlineData("<header><site-menu><template shadowrootmode=\"open\"><a href=\"/\">Home</a></template></site-menu></header>"
        + "<main>Loading...</main>")]
    [InlineData("<nav style=\"display: contents\">Home</nav><main>Loading...</main>")]
    [InlineData("<nav>Home</nav><main>Loading...</main><form role=\"search\"><input name=\"q\"></form>")]
    [InlineData("<main>Loading...</main><form role=\"dialog\">Cookies <button>OK</button></form>")]
    [InlineData("<nav>Home</nav><main>Loading...</main><form class=\"cookie-banner\"><input type=\"checkbox\"></form>")]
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

    [Theory]
    [InlineData("<nav>", "</nav><main><p>Loading...</p></main>")]
    [InlineData("<nav>", "</nav><main></main>")]
    [InlineData("<nav>", "</nav><main>" + Spinner + "</main>")]
    [InlineData("<nav>", "</nav><main><h1>Shop</h1>" + Boxes + "</main>")]
    [InlineData("<nav>", "</nav><main><img src=\"data:image/gif;base64,R0lGODlhAQABAAAAACw=\" alt=\"leer\">Lädt</main>")]
    [InlineData("<header><h2>Shop</h2><input>", "</header><main><p>読み込み中</p></main><footer>" + Imprint + "</footer>")]
    [InlineData("<div class=\"top menu\"><h3>Shop</h3>", "</div><div class=\"content\"><p>Loading...</p></div>")]
    [InlineData("<div>", "</div><div>Loading...</div>")]
    [InlineData("<nav>", "</nav><main>Loading...</main><form role=\"dialog\"><input type=\"checkbox\"></form>")]
    [InlineData("<nav>", "</nav><main>Loading...</main><div style=\"position: fixed; bottom: 0\">" + Imprint + "</div>")]
    [InlineData("<nav>", "</nav><main>Loading...</main><div role=\"dialog\">" + Imprint + "<button>Ok</button></div>")]
    public async Task Given_A_Menu_Beside_A_Part_Still_To_Come_It_Is_Waited_For(string start, string end)
    {
        // Act
        var page = await LoadAsync(PageAt(Late($"{start}{Links}{end}", 1_500)));

        // Assert
        TextOf(page).Should().Contain(Pages.Article);
        page.IsUnfinished.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Script_That_Is_Still_At_Work_On_A_Short_Page_What_It_Writes_Is_There()
    {
        // Arrange
        var url = PageWith($$"""
            <main id="page"><h1>Shop</h1></main>
            <script>
              const start = performance.now();
              const work = () => {
                const until = performance.now() + 40;
                while (performance.now() < until) { }
                if (performance.now() - start < 1500) setTimeout(work);
                else page.insertAdjacentHTML('beforeend', {{Written(Pages.Article)}});
              };
              work();
            </script>
            """);

        // Act
        var page = await LoadAsync(PageAt(url));

        // Assert
        TextOf(page).Should().Contain(Pages.Article);
    }

    [Theory]
    [InlineData("<nav>", "</nav><main><h1>Kontakt</h1><p>Rufen Sie uns an.</p></main>")]
    [InlineData("<nav>", "</nav><main><form><input name=\"user\"><button>Go</button></form></main>")]
    [InlineData("<nav>", "</nav><main><a href=\"/1\"><img src=\"/1.png\"></a><a href=\"/2\"><img src=\"/2.png\"></a></main>")]
    [InlineData("<nav>", "</nav><main></main><div>" + Imprint + "</div>")]
    [InlineData("<nav>", "</nav><main><app-shop><template shadowrootmode=\"open\"><h1>Shop</h1></template></app-shop></main>")]
    [InlineData("<nav>", "</nav><main><iframe srcdoc=\"<h1>Shop</h1>\"></iframe></main>")]
    [InlineData("<div class=\"menu\">", "</div><h1>Shop</h1><p>Geschlossen</p>")]
    [InlineData("<h1>Verzeichnis</h1><div>", "</div>")]
    [InlineData("<div>", "</div><a href=\"/a\"><h2>Kabine</h2></a><a href=\"/b\"><h2>Sessel</h2></a>")]
    [InlineData("<div>", "</div><a href=\"/a\"><img src=\"/a.png\"></a><a href=\"/b\"><img src=\"/b.png\"></a>")]
    [InlineData("<div>", "</div><article class=\"category-cookies cookie-post\">" + Imprint + "</article>")]
    [InlineData("<nav>", "</nav><form role=\"search\"><input name=\"q\"><button>Suche</button></form>")]
    [InlineData("<nav>", "</nav><form><h1>Suche</h1><select name=\"matches\"></select><input name=\"localName\"></form>")]
    [InlineData("<aside>", "</aside><section><header><h1>todos</h1><input></header><main></main></section>")]
    [InlineData("<main>", "</main>")]
    [InlineData("<body class=\"nav menu\"><p>" + Imprint + "</p><div>", "</div>")]
    [InlineData("<nav>" + Spinner, "</nav><main><h1>Shop</h1><p>Geschlossen</p></main>")]
    public async Task Given_A_Menu_Beside_A_Short_Finished_Part_It_Is_Not_Waited_For(string start, string end)
    {
        // Arrange
        var url = Late($"{start}{Links}{end}", 60_000);

        // Act
        var page = await LoadAtOnceAsync(PageAt(url));

        // Assert
        TextOf(page).Should().NotContain(Pages.Article);
        page.IsUnfinished.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Menu_Beside_A_Part_That_Never_Comes_The_Page_Is_Taken_Unfinished()
    {
        // Act
        var page = await LoadAsync(PageAt(Late($"<nav>{Links}</nav><main>Loading...</main>", 60_000)));

        // Assert
        page.IsUnfinished.Should().BeTrue();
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
        // Arrange
        var url = Late(body, 60_000);

        // Act
        var page = await LoadAtOnceAsync(PageAt(url));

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
    public async Task Given_An_Ornament_Beside_The_Content_Of_A_Page_That_Never_Rests_The_Page_Is_Finished()
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/tick", SiteAnswers.Status(204))
            .Answer("/", SiteAnswers.Html(
                $"<body><h1>Shop</h1>{Spinner}<script>setInterval(() => fetch('/tick'), 50)</script></body>"));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/")));

        // Assert
        page.IsUnfinished.Should().BeFalse();
    }

    // Most of the time is over at once, so what is left of it is as short on a busy machine
    [Fact]
    public async Task Given_A_Short_Timeout_The_Page_Is_Read_Before_It_Is_Over()
    {
        // Arrange
        var clock = new SkippingClock();
        var request = PageAt(EmptyAndHurried(clock, Timeouts.Fetch * 3)) with
        {
            Timeout = Timeouts.Fetch * 4
        };

        // Act
        var page = await LoadPatientlyAsync(request, clock).WaitAsync(Timeouts.Fetch, TimeProvider.System, Ct);

        // Assert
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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_A_Sentence_Whose_Page_Is_Still_At_Work_It_Is_Taken_Unfinished(bool hasActions)
    {
        // Arrange
        PageAction[] actions = hasActions ? [new WaitAction { Milliseconds = 1 }] : [];
        var url = PageWith(
            """
            <p>Loading...</p>
            <script>
              const work = () => {
                const until = performance.now() + 40;
                while (performance.now() < until) { }
                setTimeout(work);
              };
              work();
            </script>
            """);

        // Act
        var page = await LoadAsync(PageAt(url, needs => needs with { Actions = actions }));

        // Assert
        page.IsUnfinished.Should().BeTrue();
    }

    [Theory]
    [InlineData("<p>You are unsubscribed.</p>")]
    [InlineData("<header><img src=\"/logo.png\" width=\"90\" height=\"40\"></header><main>We are closed today.</main>")]
    [InlineData("<main><p>Thank you.</p><p>Your order is <b>in</b>.</p></main>")]
    public async Task Given_A_Sentence_That_Stays_All_There_Is_It_Is_The_Page(string body)
    {
        // Act
        var page = await LoadAsync(PageAt(Late(body, 60_000)));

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
        var url = Late("<div id=\"root\"></div><i class=\"ready\">!</i>", 60_000);

        // Act
        var page = await LoadAtOnceAsync(PageAt(url, needs => needs with { WaitSelector = ".ready" }));

        // Assert
        TextOf(page).Should().NotContain(Pages.Article);
        page.IsUnfinished.Should().BeFalse();
    }

    // A page Crawlstone waits for takes at least twice as long; one it doesn't is there much sooner, even if busy
    private async Task<FetchedPage> LoadAtOnceAsync(FetchRequest request)
    {
        var generous = request with
        {
            Timeout = Timeouts.Tracked * 2
        };

        return await LoadPatientlyAsync(generous, TimeProvider.System)
            .WaitAsync(Timeouts.Fetch, TimeProvider.System, Ct);
    }

    // So that no page is taken as it is for want of Crawlstone's own patience
    private Task<FetchedPage> LoadPatientlyAsync(FetchRequest request, TimeProvider time)
    {
        var settings = new BrowserSettings
        {
            MaxSettleMs = (int)(Timeouts.Tracked * 10).TotalMilliseconds
        };

        var rung = ActivatorUtilities.CreateInstance<BrowserRung>(
            Host.Services, new FixedOptions<BrowserSettings>(settings), new NetworkClock(time));

        return rung.FetchAsync(request, Egress.Direct, Ct);
    }

    private Uri Late(string body, int milliseconds) =>
        PageWith($$"""
            {{body}}
            <script>
              const write = () => document.body.insertAdjacentHTML('beforeend', {{Written(Pages.Article)}});
              setTimeout(write, {{milliseconds}});
            </script>
            """);

    // An app that never shows anything, and so much time is over a second after it came
    private Uri EmptyAndHurried(SkippingClock clock, TimeSpan skipped) =>
        Site.NewHost()
            .Answer("/skip", context =>
            {
                clock.Skip(skipped);
                return SiteAnswers.Status(204)(context);
            })
            .Answer("/", SiteAnswers.Html(Scripted("setTimeout(() => fetch('/skip'), 1000)")))
            .Url("/");

    // So that the page's source doesn't hold what the page shows
    private static string Written(string html) => $"atob('{Convert.ToBase64String(Encoding.UTF8.GetBytes(html))}')";

    private Uri PageWith(string body) =>
        Site.NewHost()
            .Answer("/", SiteAnswers.Html($"<!doctype html><html><body>{body}</body></html>"))
            .Url("/");
}
