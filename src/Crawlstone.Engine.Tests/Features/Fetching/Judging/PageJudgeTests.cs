using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Fetching.Judging;
using Crawlstone.Engine.Tests.Features.Fetching.Support;

namespace Crawlstone.Engine.Tests.Features.Fetching.Judging;

public class PageJudgeTests : UnitTestBase
{
    private const string Challenge = "<title>Just a moment...</title>";

    private const string Shell = "<html><body><div id=\"root\"></div><script src=\"/app.js\"></script></body></html>";

    private FetchingTestData Pages => Data.Of<FetchingTestData>();

    [Fact]
    public void Given_An_Article_It_Is_Ok()
    {
        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html(Pages.Page));

        // Assert
        verdict.Should().Be(PageVerdict.Ok);
    }

    [Fact]
    public void Given_Megabytes_Of_Unclosed_Tags_It_Is_Judged_At_Once()
    {
        // Arrange
        var page = FetchedPages.Html("<noscript>" + new string('<', 5_000_000));

        // Act
        var verdict = ThreadWork.Within(Timeouts.LinearWork, () => PageJudge.Judge(page));

        // Assert
        verdict.State.Should().Be(PageState.Empty);
    }

    [Fact]
    public void Given_An_Article_About_A_Vendor_Its_Markers_Do_Not_Count()
    {
        // Arrange
        var page = FetchedPages.Html($"{Pages.Page}<code>_cf_chl_opt</code>", 503);

        // Act
        var verdict = PageJudge.Judge(page);

        // Assert
        verdict.State.Should().Be(PageState.Ok);
    }

    [Theory]
    [InlineData(200)]
    [InlineData(404)]
    [InlineData(500)]
    public void Given_A_Marker_With_A_Status_Its_Vendor_Never_Sends_It_Does_Not_Count(int status)
    {
        // Arrange
        var page = FetchedPages.Html($"{Challenge}<p>{Pages.Notice}</p>", status);

        // Act
        var verdict = PageJudge.Judge(page);

        // Assert
        verdict.State.Should().Be(PageState.Ok);
    }

    [Theory]
    [InlineData(403, "text/html")]
    [InlineData(429, "text/html")]
    [InlineData(403, "application/json")]
    [InlineData(429, "application/pdf")]
    public void Given_A_Refusing_Status_Alone_The_Page_Is_Blocked(int status, string contentType)
    {
        // Act
        var verdict = PageJudge.Judge(FetchedPages.Of(Pages.Article, contentType, status));

        // Assert
        verdict.State.Should().Be(PageState.Blocked);
        verdict.Reason.Should().Be($"The site answered {status}");
    }

    [Theory]
    [InlineData(401)]
    [InlineData(404)]
    [InlineData(405)]
    [InlineData(410)]
    [InlineData(500)]
    [InlineData(503)]
    public void Given_Another_Failing_Status_The_Site_Answered(int status)
    {
        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html("", status));

        // Assert
        verdict.State.Should().Be(PageState.Ok);
    }

    [Theory]
    [InlineData("<div id=\"root\"></div>")]
    [InlineData("<div class=x id=app>\n  </div>")]
    [InlineData("<main id='__next'><!-- filled later --></main>")]
    [InlineData("<div id=\"__nuxt\"></div>")]
    [InlineData("<app-root></app-root>")]
    [InlineData("<noscript>You need to enable <b>JavaScript</b> to run this app.</noscript><p>Loading</p>")]
    [InlineData("<div>Loading</div><script></script><script></script><script></script><script></script>"
        + "<script></script><script></script>")]
    public void Given_A_Page_Its_Script_Fills_It_Needs_The_Script(string body)
    {
        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html($"<html><body>{body}</body></html>"));

        // Assert
        verdict.State.Should().Be(PageState.NeedsScript);
    }

    [Theory]
    [InlineData("<div id=\"root\"><p>Served with its content</p></div>")]
    [InlineData("<div data-id=\"root\"></div><p>Short</p>")]
    [InlineData("<noscript><img src=\"/pixel?type=javascript\"></noscript><p>Short</p>")]
    [InlineData("<script></script><script></script><script></script><script></script><script></script>"
        + "<script></script><p>Short</p>")]
    public void Given_A_Short_Page_With_Content_Of_Its_Own_It_Is_Ok(string body)
    {
        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html($"<html><body>{body}</body></html>"));

        // Assert
        verdict.State.Should().Be(PageState.Ok);
    }

    // Over plain HTTP one refresh is followed; what still refreshes behind it waits for its site
    [Theory]
    [InlineData("0", null)]
    [InlineData("0;url=/next", null)]
    [InlineData("0.5; URL='https://other.example/#top'", null)]
    [InlineData("3;url=/next", "0")]
    [InlineData("300", "0;url=/next")]
    public void Given_A_Page_That_Refreshes_At_Once_It_Is_Unfinished(string content, string? header)
    {
        // Act
        var verdict = PageJudge.Judge(RefreshingPage(content, header));

        // Assert
        verdict.State.Should().Be(PageState.Unfinished);
    }

    [Theory]
    [InlineData("1", "5;url=/next")]
    [InlineData("0;url=#top", "0;url=#")]
    [InlineData("0;url=shop-app://open", "0;url=mailto:shop@shop.test")]
    public void Given_A_Refresh_That_Leaves_Time_To_Read_Or_Brings_No_Page_It_Is_Ok(string content, string header)
    {
        // Act
        var verdict = PageJudge.Judge(RefreshingPage(content, header));

        // Assert
        verdict.State.Should().Be(PageState.Ok);
    }

    // Chrome has followed what there was to follow, and says itself when the page is unfinished
    [Fact]
    public void Given_A_Refresh_In_A_Rendered_Page_It_Is_Ok()
    {
        // Act
        var verdict = PageJudge.Judge(RefreshingPage("0;url=/file.zip", null) with { IsRendered = true });

        // Assert
        verdict.State.Should().Be(PageState.Ok);
    }

    [Fact]
    public void Given_A_Frame_Around_Data_A_Script_Writes_It_May_Need_The_Script()
    {
        // Arrange
        var frame = $"<h1>{Pages.Title}</h1><p>{Pages.Notice}</p><a href=\"/login\">Login</a>";

        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html($"<body>{frame}<script>{Pages.Quotes}</script></body>"));

        // Assert
        verdict.State.Should().Be(PageState.MayNeedScript);
    }

    [Fact]
    public void Given_A_Short_Page_Behind_The_Scripts_Of_WordPress_It_Is_Ok()
    {
        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html(WordPressPage.Contact));

        // Assert
        verdict.Should().Be(PageVerdict.Ok);
    }

    [Fact]
    public void Given_More_Text_In_The_Page_Than_In_Its_Script_It_Is_Ok()
    {
        // Arrange
        var visible = string.Concat(Enumerable.Repeat("<p>Nine words of a page that needs no script.</p>", 24));

        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html($"{visible}<script>var a = \"{Text(700)}\";</script>"));

        // Assert
        verdict.Should().Be(PageVerdict.Ok);
    }

    [Theory]
    [InlineData("<script>", 1_500)]
    [InlineData("<script>", 3_000)]
    [InlineData("<script src=\"/app.js\">", 3_000)]
    [InlineData("<script type=\"application/ld+json\">", 3_000)]
    public void Given_A_Short_Page_With_A_Script_That_Writes_Nothing_It_Is_Ok(string script, int length)
    {
        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html($"<p>{Pages.Notice}</p>{script}{DataOf(length)}</script>"));

        // Assert
        verdict.Should().Be(PageVerdict.Ok);
    }

    [Fact]
    public void Given_A_Short_Page_With_A_Library_In_It_Its_Messages_Do_Not_Count()
    {
        // Arrange
        var code = string.Concat(Enumerable.Repeat("a=b.replace(/'/g,c);", 70));
        var library = string.Concat(Enumerable.Repeat($"{code}throw\"Unknown option\";", 60));

        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html($"<p>{Pages.Notice}</p><script>{library}</script>"));

        // Assert
        verdict.Should().Be(PageVerdict.Ok);
    }

    [Fact]
    public void Given_An_Article_With_A_Long_Script_It_Is_Ok()
    {
        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html($"{Pages.Article}<script>{Pages.Quotes}</script>"));

        // Assert
        verdict.Should().Be(PageVerdict.Ok);
    }

    [Fact]
    public void Given_A_Long_Page_Beside_An_Empty_Root_It_Is_Ok()
    {
        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html($"<div id=\"app\"></div>{Pages.Article}"));

        // Assert
        verdict.State.Should().Be(PageState.Ok);
    }

    [Theory]
    [InlineData("<dialog hidden><p>", "</p></dialog><dialog hidden><p>", "</p></dialog>")]
    [InlineData("<div class=\"x\" hidden><div>", "</div></div><div hidden=\"until-found\">", "</div>")]
    public void Given_A_Shell_Beside_Hidden_Text_It_Needs_The_Script(string first, string second, string end)
    {
        // Arrange
        var hidden = $"{first}{Text(400)}{second}{Text(400)}{end}";
        var html = $"<body><div id=\"root\"></div>{hidden}{hidden}</body>";

        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html(html));

        // Assert
        verdict.State.Should().Be(PageState.NeedsScript);
    }

    [Theory]
    [InlineData("<div hidden id=\"S:0\">", "<div hidden id=\"S:1\">")]
    [InlineData("<div hidden id=\":R1:S:a\">", "<div hidden id=\":R1:S:1f\">")]
    [InlineData("<div class=\"hidden\">", "<div style=\"overflow: hidden\">")]
    [InlineData("<div hidden>", "<div>")]
    public void Given_Text_That_The_Content_Keeps_The_Page_Is_Ok(string first, string second)
    {
        // Arrange
        var html = $"<div id=\"root\"></div>{first}{Text(800)}</div>{second}{Text(400)}</div>";

        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html(html));

        // Assert
        verdict.State.Should().Be(PageState.Ok);
    }

    [Theory]
    [InlineData("<main><p>Loading...</p></main>")]
    [InlineData("<main class=\"x\"></main><footer><a href=\"/imprint\">Imprint</a> Muster GmbH</footer>")]
    [InlineData("<MAIN><nav><a href=\"/\">Home</a></nav><img src=\"data:image/gif;base64,R0lGODlhAQAB\">Lädt</MAIN>")]
    [InlineData("<main><p>Loading...</p><h1 hidden>Later</h1></main>")]
    [InlineData("<div class=\"content\"><p>Loading...</p></div>")]
    public void Given_A_Menu_Beside_A_Main_Part_That_Says_Nothing_It_May_Need_The_Script(string main)
    {
        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html($"{Menu}{main}<script src=\"/app.js\"></script>"));

        // Assert
        verdict.State.Should().Be(PageState.MayNeedScript);
    }

    [Theory]
    [InlineData("<main><p>Loading...</p></main>", "<script type=\"application/ld+json\">{}</script>")]
    [InlineData("<main><h1>Kontakt</h1><p>Rufen Sie an.</p></main>", "<script></script>")]
    [InlineData("<main><a href=\"/1\"><img src=\"/1.png\"></a></main>", "<script></script>")]
    [InlineData("<main></main><p>A page that keeps its main part empty and writes what it has to say beside it, at some "
        + "length and in full sentences.</p>", "<script></script>")]
    [InlineData("<main><iframe src=\"/booking\"></iframe></main>", "<script></script>")]
    [InlineData("<main-nav></main-nav><h1>Kontakt</h1>", "<script></script>")]
    [InlineData("<main><textarea></textarea></main>", "<script></script>")]
    [InlineData("<a href=\"/1\"><h2>Kabine</h2></a><a href=\"/2\"><h2>Sessel</h2></a>", "<script></script>")]
    public void Given_A_Menu_Beside_A_Part_Of_Its_Own_The_Page_Is_Ok(string part, string script)
    {
        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html($"{Menu}{part}{script}"));

        // Assert
        verdict.State.Should().Be(PageState.Ok);
    }

    [Theory]
    [InlineData("<script type=\"application/json\" id=\"__NUXT_DATA__\">", 3)]
    [InlineData("<script>window.__DATA__ =", 3)]
    [InlineData("<script>", 1)]
    public void Given_Data_Many_Times_As_Long_As_The_Page_It_May_Need_The_Script(string script, int paragraphs)
    {
        // Arrange
        var text = string.Concat(Enumerable.Repeat($"<p>{Words(1)}</p>", paragraphs));
        var data = string.Join(',', Enumerable.Range(1, 300).Select(number => $"\"{Words(number)}\""));

        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html($"<h1>Shop</h1>{text}{script}[{data}]</script>"));

        // Assert
        verdict.State.Should().Be(PageState.MayNeedScript);
    }

    [Theory]
    [InlineData(300, 60, "application/json")]
    [InlineData(20, 1, "application/json")]
    [InlineData(300, 1, "application/ld+json")]
    public void Given_Data_The_Page_Mostly_Shows_Or_That_Is_Little_It_Is_Ok(int sentences, int shown, string type)
    {
        // Arrange
        var data = string.Join(',', Enumerable.Range(1, sentences).Select(number => $"\"{Words(number)}\""));
        var text = string.Concat(Enumerable.Range(1, shown).Select(number => $"<p>{Words(number)}</p>"));

        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html(
            $"<h1>Shop</h1>{text}<p>{Words(1)}</p><script type=\"{type}\">[{data}]</script>"));

        // Assert
        verdict.State.Should().Be(PageState.Ok);
    }

    [Fact]
    public void Given_One_Sentence_Many_Times_In_The_Data_It_Counts_Once()
    {
        // Arrange
        var data = string.Join(',', Enumerable.Repeat($"\"{Words(1)}\"", 300));

        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html(
            $"{Words(1)}{Words(2)}{Words(3)}<script type=\"application/json\">[{data}]</script>"));

        // Assert
        verdict.State.Should().Be(PageState.Ok);
    }

    [Fact]
    public void Given_Data_With_Markup_In_It_Its_Text_Counts()
    {
        // Arrange
        var data = string.Join(',', Enumerable.Range(1, 300).Select(number =>
            $"\"<p class=\\\"text\\\"><a href=\\\"/{number}\\\">More</a> {Words(number)}</p>\""));

        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html(
            $"{Words(1)}{Words(2)}{Words(3)}<script type=\"application/json\">[{data}]</script>"));

        // Assert
        verdict.State.Should().Be(PageState.MayNeedScript);
    }

    [Theory]
    [InlineData("<app-code _ngcontent=\"1\"><!----></app-code>", 5, true)]
    [InlineData("<app-code><!----></app-code>", 4, false)]
    [InlineData("<app-code></app-code>", 20, false)]
    [InlineData("<app-code><p>Code</p><!----></app-code>", 20, false)]
    public void Given_Places_Of_Components_That_Are_Empty_Many_Of_Them_Need_The_Script(
        string place, int count, bool needsScript)
    {
        // Arrange
        var places = string.Concat(Enumerable.Repeat(place, count));

        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html($"{Pages.Article}{places}<script src=\"/a.js\"></script>"));

        // Assert
        (verdict.State == PageState.MayNeedScript).Should().Be(needsScript);
    }

    [Theory]
    [InlineData("<a-", "a-")]
    [InlineData("<script>\"", "\\")]
    [InlineData("<script>", "\"")]
    [InlineData("", "<script>")]
    [InlineData("", "<app-code><!---->")]
    public void Given_A_Hostile_Page_It_Is_Judged_In_Time(string start, string part)
    {
        // Arrange
        var html = start + string.Concat(Enumerable.Repeat(part, 4_000_000 / part.Length));
        Action judging = () => PageJudge.Judge(FetchedPages.Html(html));

        // Act & Assert
        judging.ExecutionTime().Should().BeLessThan(Timeouts.Tracked);
    }

    [Fact]
    public void Given_A_Long_Page_Behind_A_Hidden_Menu_It_Is_Ok()
    {
        // Arrange
        var menu = string.Concat(Enumerable.Repeat($"<nav hidden><p>{Text(900)}</p></nav>", 3));

        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html($"<div id=\"app\"></div>{menu}{Pages.Article}"));

        // Assert
        verdict.State.Should().Be(PageState.Ok);
    }

    [Theory]
    [InlineData("<p>Loading, please wait</p>", "The page still waited for its script")]
    [InlineData("<svg></svg>", "The page still waited for its script")]
    [InlineData("<div id=\"root\"></div>", "The page shows no text and no image")]
    public void Given_A_Rendered_Page_That_Still_Waited_It_Is_No_Page_Yet(string body, string reason)
    {
        // Arrange
        var page = FetchedPages.Html(body) with
        {
            IsRendered = true,
            IsUnfinished = true
        };

        // Act
        var verdict = PageJudge.Judge(page);

        // Assert
        verdict.Reason.Should().Be(reason);
        verdict.Outcome.Should().Be(AttemptOutcome.Empty);
    }

    [Fact]
    public void Given_A_Rendered_Shell_The_Browser_Found_Nothing()
    {
        // Arrange
        var page = FetchedPages.Html(Shell) with
        {
            IsRendered = true
        };

        // Act
        var verdict = PageJudge.Judge(page);

        // Assert
        verdict.State.Should().Be(PageState.Empty);
    }

    [Theory]
    [InlineData("")]
    [InlineData("<html><head><title>Only a title</title></head><body> \n&nbsp;</body></html>")]
    [InlineData("<style>p { color: red }</style><!-- nothing -->")]
    public void Given_Nothing_To_See_It_Is_Empty(string html)
    {
        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html(html));

        // Assert
        verdict.State.Should().Be(PageState.Empty);
    }

    [Fact]
    public void Given_An_Image_Alone_It_Is_Ok()
    {
        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html("<body><img src=\"/poster.png\"></body>"));

        // Assert
        verdict.State.Should().Be(PageState.Ok);
    }

    [Theory]
    [InlineData("{}", "application/json")]
    [InlineData("%PDF-1.7", "application/pdf")]
    [InlineData("<div id=\"root\"></div>", "text/plain")]
    [InlineData("%PDF-1.7", null)]
    public void Given_Something_Else_Than_Html_It_Is_Ok_As_It_Is(string body, string? contentType)
    {
        // Act
        var verdict = PageJudge.Judge(FetchedPages.Of(body, contentType));

        // Assert
        verdict.State.Should().Be(PageState.Ok);
    }

    [Fact]
    public void Given_Markup_Without_A_Type_It_Is_Judged_As_Html()
    {
        // Act
        var verdict = PageJudge.Judge(FetchedPages.Of(Shell, contentType: null));

        // Assert
        verdict.State.Should().Be(PageState.NeedsScript);
    }

    [Fact]
    public void Given_A_Page_Of_A_Million_Nested_Tags_It_Is_Judged_All_The_Same()
    {
        // Arrange
        var html = string.Concat(Enumerable.Repeat("<div><p a='", 400_000));

        // Act
        var verdict = PageJudge.Judge(FetchedPages.Html(html));

        // Assert
        verdict.Outcome.Should().Be(AttemptOutcome.Empty);
    }

    // Longer than the scanner reads of a page whose own part it knows
    private static string Menu { get; } =
        $"<header><nav>{string.Concat(Enumerable.Range(1, 200).Select(number => $"<a href=\"/{number}\">Abteilung {number}</a> "))}</nav></header>";

    private static string Words(int number) => $"The cabin number {number} carries ten people up the mountain in all weathers.";

    private static string Text(int length) => string.Concat(Enumerable.Repeat("word ", length / 5));

    private static string DataOf(int length) => $"var data = '{new string('x', length)}';";

    private FetchedPage RefreshingPage(string content, string? header)
    {
        var headers = header is null
            ? new Dictionary<string, string>()
            : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["Refresh"] = header };

        return FetchedPages.Html($"<meta http-equiv=refresh content=\"{content}\">{Pages.Page}") with
        {
            Headers = headers
        };
    }
}
