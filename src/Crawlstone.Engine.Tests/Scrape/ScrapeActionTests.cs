using System.Buffers.Binary;
using System.Text.Json;
using System.Text.Json.Nodes;
using Alba;
using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Firecrawl.Endpoints;
using Crawlstone.Engine.Infrastructure.Blobs;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Endpoints;
using Crawlstone.Engine.Scrape.Files;
using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Settings.Options;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Scrape.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Scrape;

public class ScrapeActionTests(ActionFixture fixture) : TestBase(fixture), IClassFixture<ActionFixture>
{
    private static readonly byte[] PngStart = [0x89, 0x50, 0x4E, 0x47];

    private static Caller Member => new(CallerKind.User, null, "Anna Gruber");

    [Fact]
    public async Task Given_A_Screenshot_It_Is_A_File_That_Expires()
    {
        // Arrange
        var site = ActionSite();
        var request = PageOf(site) with
        {
            Formats = [new ScreenshotFormat()]
        };

        // Act
        var result = await ScrapeAsync(request);

        // Assert
        var content = await ReadFileAsync(result.Screenshot!);
        content.Take(4).Should().Equal(PngStart);
        result.Screenshot!.Url.Should().StartWith("/files/");
        result.Screenshot.ExpiresAt.Should().Be(Fixture.Clock.GetUtcNow().AddHours(new RetentionOptions().FileHours));
        result.Markdown.Should().BeNull();
    }

    [Fact]
    public async Task Given_No_Element_For_The_Screenshot_Only_A_Page_Of_A_Job_Is_Kept()
    {
        // Arrange
        var request = PageOf(ActionSite()) with
        {
            Formats = [new MarkdownFormat(), new ScreenshotFormat { Selector = "#none" }]
        };
        var scraper = Host.Services.GetRequiredService<IScraper>();

        // Act
        var scrape = () => ScrapeAsync(request);
        var page = await scraper.ScrapeAsync(request, new Caller(CallerKind.Job, null, "Crawl"), Ct);

        // Assert
        var error = await scrape.Assert.FailsWithAsync(ErrorCode.Unprocessable);
        page.Markdown.Should().NotBeEmpty();
        page.Screenshot.Should().BeNull();
        page.Warnings.Should().Equal(error.Message);
    }

    [Fact]
    public async Task Given_A_Webp_The_File_Says_So()
    {
        // Arrange
        var request = PageOf(ActionSite()) with
        {
            Formats = [new ScreenshotFormat { Format = ImageFormat.Webp }]
        };

        // Act
        var result = await ScrapeAsync(request);

        // Assert
        var token = result.Screenshot!.Url[(result.Screenshot.Url.LastIndexOf('/') + 1)..];
        await using var blob = await Host.Services.GetRequiredService<IBlobStore>().OpenAsync(token, Ct);
        blob!.ContentType.Should().Be("image/webp");
    }

    [Fact]
    public async Task Given_An_Element_The_Picture_Of_An_Action_Shows_It_Alone()
    {
        // Arrange
        var size = new ScriptAction { Source = "document.getElementById('box').offsetHeight" };
        var shot = new ScreenshotAction { Selector = "#box" };

        // Act
        var result = await ScrapeAsync(With(ActionSite(), size, shot));

        // Assert
        var picture = await ReadFileAsync(result.Actions!.Screenshots[0]);
        var height = result.Actions.Scripts[0].Value!.Value.GetInt32();
        BinaryPrimitives.ReadInt32BigEndian(picture.AsSpan(20)).Should().BeCloseTo(height, 1);
    }

    [Fact]
    public async Task Given_Typed_And_Clicked_Actions_The_Page_Shows_Their_Result()
    {
        // Arrange
        var site = ActionSite();
        var request = With(
            site,
            new TypeAction { Selector = "#name", Text = "Anna" },
            new ClickAction { Selector = "#greet" },
            new ClickAction { Selector = ".add", All = true },
            new WaitAction { Selector = "#out" });

        // Act
        var result = await ScrapeAsync(request);

        // Assert
        result.Markdown.Should().Contain("Hello Anna");
        result.Markdown.Should().Contain("one");
        result.Markdown.Should().Contain("two");
    }

    [Fact]
    public async Task Given_Actions_That_Make_Results_Each_Is_There_In_Order()
    {
        // Arrange
        var site = ActionSite();
        var request = With(
            site,
            new ScrapeAction(),
            new ScriptAction { Source = "({ title: document.title, ids: [1, 2] })" },
            new ScrollAction { Selector = "#box", Amount = new ScrollAmount(ScrollUnit.Max) },
            new ScriptAction { Source = "document.getElementById('box').scrollTop" },
            new ScrollAction(),
            new ScriptAction { Source = "window.scrollY" },
            new ScreenshotAction { Quality = 60 },
            new PdfAction { Format = "A4" },
            new WaitAction { Milliseconds = 10 },
            new PressAction { Key = "Tab" });

        // Act
        var result = await ScrapeAsync(request);

        // Assert
        var actions = result.Actions!;
        actions.Scrapes.Should().ContainSingle(scrape => scrape.Html.Contains("Order form"));
        actions.Scripts[0].Value!.Value.GetRawText().Should().Be("""{"title":"Actions","ids":[1,2]}""");
        actions.Scripts[1].Value!.Value.GetInt32().Should().Be(800);
        actions.Scripts[2].Value!.Value.GetInt32().Should().BePositive();
        var picture = await ReadFileAsync(actions.Screenshots[0]);
        picture.Take(2).Should().Equal(0xFF, 0xD8);
        var pdf = await ReadFileAsync(actions.Pdfs[0]);
        pdf.Take(4).Should().Equal("%PDF"u8.ToArray());
    }

    [Fact]
    public async Task Given_Actions_Each_Has_Its_Outcome()
    {
        // Arrange
        var request = With(ActionSite(), new WaitAction { Milliseconds = 200 }, new TypeAction { Text = "Anna" });

        // Act
        var result = await ScrapeAsync(request);

        // Assert
        var outcomes = result.Actions!.Outcomes;
        outcomes.Select(outcome => outcome.Index).Should().Equal(0, 1);
        outcomes.Select(outcome => outcome.Type).Should().Equal("wait", "type");
        outcomes.Should().OnlyContain(outcome => outcome.Status == ActionStatus.Applied && outcome.Error == null);
        outcomes[0].Duration.Should().BeGreaterThan(TimeSpan.FromMilliseconds(150));
    }

    [Theory]
    [InlineData(ImageFormat.Jpeg, 0xFF)]
    [InlineData(ImageFormat.Png, 0x89)]
    public async Task Given_A_Format_The_Picture_Of_An_Action_Has_It(ImageFormat format, byte start)
    {
        // Act
        var result = await ScrapeAsync(With(ActionSite(), new ScreenshotAction { Format = format }));

        // Assert
        var picture = await ReadFileAsync(result.Actions!.Screenshots[0]);
        picture[0].Should().Be(start);
    }

    [Fact]
    public async Task Given_An_Element_In_A_Shadow_Root_The_Scroll_Moves_It_And_Not_The_Page()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(ActionPage.Shadowed));
        var request = With(
            site,
            new ScrollAction { Selector = "#inner", Amount = new ScrollAmount(ScrollUnit.Max) },
            new ScriptAction { Source = "document.querySelector('x-box').shadowRoot.getElementById('inner').scrollTop" },
            new ScriptAction { Source = "window.scrollY" });

        // Act
        var result = await ScrapeAsync(request);

        // Assert
        result.Actions!.Scripts[0].Value!.Value.GetInt32().Should().Be(800);
        result.Actions!.Scripts[1].Value!.Value.GetInt32().Should().Be(0);
    }

    [Fact]
    public async Task Given_A_Click_On_All_Those_That_Go_Away_Or_Come_Later_Are_Clicked_Too()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(ActionPage.Closing));

        // Act
        var result = await ScrapeAsync(With(site, new ClickAction { Selector = ".close", All = true }));

        // Assert
        result.Markdown.Should().Contain("Closed 1 2 3 4 5");
    }

    [Fact]
    public async Task Given_A_Click_On_All_And_None_The_Next_Action_Runs()
    {
        // Arrange
        var request = With(
            ActionSite(),
            new ClickAction { Selector = "#missing", All = true },
            new ScriptAction { Source = "document.title" });

        // Act
        var result = await ScrapeAsync(request);

        // Assert
        result.Actions!.Scripts[0].Value!.Value.GetString().Should().Be("Actions");
    }

    [Fact]
    public async Task Given_Directions_And_Amounts_The_Element_Moves_By_Them()
    {
        // Arrange
        var where = new ScriptAction { Source = "document.getElementById('box').scrollTop" };
        var request = With(
            ActionSite(),
            new ScrollAction { Selector = "#box", Amount = new ScrollAmount(ScrollUnit.Pixels, 120) },
            where,
            new ScrollAction
            {
                Selector = "#box",
                Direction = ScrollDirection.Up,
                Amount = new ScrollAmount(ScrollUnit.Pixels, 50)
            },
            where,
            new ScrollAction { Selector = "#box" },
            where);

        // Act
        var result = await ScrapeAsync(request);

        // Assert
        result.Actions!.Scripts.Select(script => script.Value!.Value.GetInt32()).Should().Equal(120, 70, 170);
    }

    [Theory]
    [InlineData(3, 4)]
    [InlineData(50, 6)]
    public async Task Given_A_Page_That_Grows_On_Sight_The_Scrolls_Go_On_Until_It_Ends(int scrolls, int parts)
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(ActionPage.Growing));
        var request = With(
            site,
            new ScrollAction { Amount = new ScrollAmount(ScrollUnit.Max), MaxScrolls = scrolls },
            new ScriptAction { Source = "document.querySelectorAll('section').length" });

        // Act
        var result = await ScrapeAsync(request);

        // Assert
        result.Actions!.Scripts[0].Value!.Value.GetInt32().Should().Be(parts);
    }

    [Fact]
    public async Task Given_A_Page_That_Stands_Still_The_Box_In_It_Scrolls()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(ActionPage.Boxed));
        var where = new ScriptAction { Source = "document.querySelector('main').scrollTop" };
        var down = new ScrollAction { Amount = new ScrollAmount(ScrollUnit.Max) };

        // Act
        var result = await ScrapeAsync(With(site, where, down, where));

        // Assert
        var places = result.Actions!.Scripts.Select(script => script.Value!.Value.GetInt32()).ToList();
        places[0].Should().Be(0);
        places[1].Should().BeGreaterThan(2_000);
    }

    [Fact]
    public async Task Given_A_Focused_Element_Typing_Without_A_Selector_Goes_There()
    {
        // Arrange
        var request = With(
            ActionSite(),
            new ClickAction { Selector = "#name" },
            new TypeAction { Text = "Anna" },
            new PressAction { Key = "Backspace" },
            new ScriptAction { Source = "document.getElementById('name').value" });

        // Act
        var result = await ScrapeAsync(request);

        // Assert
        result.Actions!.Scripts[0].Value!.Value.GetString().Should().Be("Ann");
    }

    [Fact]
    public async Task Given_A_Picture_In_Another_Size_The_Page_Has_Its_Own_Again()
    {
        // Arrange
        var width = new ScriptAction { Source = "innerWidth" };
        var shot = new ScreenshotAction { Viewport = new Viewport(500, 400) };

        // Act
        var result = await ScrapeAsync(With(ActionSite(), width, shot, width));

        // Assert
        var picture = await ReadFileAsync(result.Actions!.Screenshots[0]);
        BinaryPrimitives.ReadInt32BigEndian(picture.AsSpan(16)).Should().Be(500);
        BinaryPrimitives.ReadInt32BigEndian(picture.AsSpan(20)).Should().Be(400);
        var widths = result.Actions.Scripts.Select(script => script.Value!.Value.GetInt32()).ToList();
        widths[1].Should().Be(widths[0]);
        widths[0].Should().BeGreaterThan(500);
    }

    [Fact]
    public async Task Given_A_Hidden_Element_To_Wait_For_The_Wait_Ends_Once_It_Shows()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html("<h1>Cart</h1><p id='total' hidden>42</p>"));
        var request = With(
            site,
            new ScriptAction { Source = "setTimeout(() => document.getElementById('total').hidden = false, 2000)" },
            new WaitAction { Selector = "#total" },
            new ScriptAction { Source = "document.getElementById('total').hidden" });

        // Act
        var result = await ScrapeAsync(request);

        // Assert
        result.Actions!.Scripts[1].Value!.Value.GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Key_The_Browser_Does_Not_Know_The_Request_Fails()
    {
        // Arrange
        var request = With(ActionSite(), new PressAction { Key = "NoSuchKey" });

        // Act
        var scrape = () => ScrapeAsync(request);

        // Assert
        var error = await scrape.Assert.FailsWithAsync(ErrorCode.Unprocessable);
        error.Message.Should().Be("actions[0] (press) names a key the browser does not know.");
    }

    [Theory]
    [InlineData("click")]
    [InlineData("scroll")]
    public async Task Given_A_Selector_That_Is_No_Css_The_Request_Is_Refused(string type)
    {
        // Arrange
        PageAction action = type == "click"
            ? new ClickAction { Selector = "a[" }
            : new ScrollAction { Selector = "a[" };

        // Act
        var scrape = () => ScrapeAsync(With(ActionSite(), action));

        // Assert
        var error = await scrape.Assert.FailsWithAsync(ErrorCode.InvalidRequest);
        error.Message.Should().Be($"actions[0] ({type} `a[`) has a selector that is not valid CSS.");
    }

    [Fact]
    public async Task Given_A_Click_To_A_Page_Robots_Txt_Closes_On_Another_Host_The_Request_Is_Refused()
    {
        // Arrange
        var other = Fixture.Site.NewHost().Robots("User-agent: *\nDisallow: /");
        var leave = new ScriptAction { Source = $"location.href = '{other.Url("/")}'" };

        // Act
        var scrape = () => ScrapeAsync(With(ActionSite(), leave));

        // Assert
        await scrape.Assert.FailsWithAsync(ErrorCode.RobotsDenied);
        other.Paths.Should().Equal("/robots.txt");
    }

    [Fact]
    public async Task Given_A_Click_That_Leads_On_The_Next_Page_Is_The_Result()
    {
        // Arrange
        var site = ActionSite().Answer("/next", SiteAnswers.Html("<h1>Second page</h1>"));
        var request = With(site, new ClickAction { Selector = "#next" });

        // Act
        var result = await ScrapeAsync(request);

        // Assert
        result.FinalUrl.Should().Be(site.Url("/next"));
        result.Markdown.Should().Contain("Second page");
    }

    // Each frame moves the numbers Chrome gives to the worlds of the second page
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Given_A_Click_To_Another_Site_Each_Script_Answers_With_Its_Page(int frames)
    {
        // Arrange
        var html = $"<title>Second</title>{string.Concat(Enumerable.Repeat("<iframe srcdoc='frame'></iframe>", frames))}";
        var other = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(html));
        var site = Fixture.Site.NewHost()
            .Answer("/", SiteAnswers.Html($"<title>First</title><a id=\"next\" href=\"{other.Url("/")}\">Next</a>"));

        var script = new ScriptAction { Source = "document.title" };
        var request = With(site, script, new ClickAction { Selector = "#next" }, script);

        // Act
        var result = await ScrapeAsync(request);

        // Assert
        var titles = result.Actions!.Scripts.Select(output => $"{output.Type} {output.Value}");
        titles.Should().Equal("string First", "string Second");
        result.FinalUrl.Should().Be(other.Url("/"));
    }

    [Fact]
    public async Task Given_A_Script_Under_A_Strict_Content_Policy_It_Still_Runs()
    {
        // Arrange
        var page = SiteAnswers.Html(ActionPage.Html).With("Content-Security-Policy", "default-src 'none'");
        var site = Fixture.Site.NewHost().Answer("/", page);
        var request = With(site, new ScriptAction { Source = "document.title" });

        // Act
        var result = await ScrapeAsync(request);

        // Assert
        result.Actions!.Scripts[0].Value!.Value.GetString().Should().Be("Actions");
    }

    [Theory]
    [InlineData("#missing", "actions[0] (click `#missing`) did not finish within 5 seconds: its element may be missing or unusable.")]
    [InlineData("#hang", "actions[0] (click `#hang`) did not finish within 5 seconds: its element may be missing or unusable.")]
    public async Task Given_A_Click_That_Cannot_Finish_The_Request_Fails_And_Frees_The_Page(
        string selector, string message)
    {
        // Arrange
        var site = ActionSite();

        // Act
        var scrape = () => ScrapeAsync(With(site, new ClickAction { Selector = selector }));

        // Assert
        var error = await scrape.Assert.FailsWithAsync(ErrorCode.Unprocessable);
        error.Message.Should().Be(message);
        var next = await ScrapeAsync(With(site, new WaitAction { Milliseconds = 1 }));
        next.Markdown.Should().Contain("Order form");
    }

    [Theory]
    [InlineData("while (true) {}", "did not finish within 5 seconds.")]
    [InlineData("new Promise(() => {})", "did not finish within 5 seconds.")]
    [InlineData("throw new Error('no')", "threw an error (line 1).")]
    [InlineData("'x'.repeat(2000000)", "returned more than 1 MB.")]
    public async Task Given_A_Script_That_Hangs_Fails_Or_Floods_The_Request_Fails(string source, string why)
    {
        // Arrange
        var site = ActionSite();

        // Act
        var scrape = () => ScrapeAsync(With(site, new ScriptAction { Source = source }));

        // Assert
        var error = await scrape.Assert.FailsWithAsync(ErrorCode.Unprocessable);
        error.Message.Should().Be($"actions[0] (script) {why}");
    }

    [Theory]
    [InlineData("JSON.stringify = () => 5; 7")]
    [InlineData("JSON.stringify = () => 'no JSON'; 7")]
    [InlineData("Object.prototype.then = done => done('x'.repeat(3000000)); 7")]
    public async Task Given_A_Script_That_Changes_The_Language_Its_Value_Is_The_Result(string source)
    {
        // Arrange
        var request = With(ActionSite(), new ScriptAction { Source = source });

        // Act
        var result = await ScrapeAsync(request);

        // Assert
        result.Actions!.Scripts[0].Value!.Value.GetInt32().Should().Be(7);
    }

    [Fact]
    public async Task Given_A_Click_To_An_Address_Crawlstone_Never_Visits_The_Request_Is_Refused()
    {
        // Arrange
        var request = With(ActionSite(), new ClickAction { Selector = "#inside" });

        // Act
        var scrape = () => ScrapeAsync(request);

        // Assert
        await scrape.Assert.FailsWithAsync(ErrorCode.BlockedAddress);
    }

    [Fact]
    public async Task Given_A_Click_That_Downloads_A_File_The_Request_Fails()
    {
        // Arrange
        var file = SiteAnswers.Text("a,b", "text/csv").With("Content-Disposition", "attachment");
        var site = ActionSite().Answer("/file", file);

        // Act
        var scrape = () => ScrapeAsync(With(site, new ClickAction { Selector = "#file" }));

        // Assert
        var error = await scrape.Assert.FailsWithAsync(ErrorCode.Unprocessable);
        error.Message.Should().Be("actions[0] (click `#file`) started a download, which Crawlstone refuses.");
    }

    [Fact]
    public async Task Given_A_Click_That_Leads_To_A_Pdf_The_Request_Fails_And_Is_Not_Tried_Again()
    {
        // Arrange
        var site = ActionSite().Answer("/file", SiteAnswers.Text("%PDF-1.7", "application/pdf"));

        // Act
        var scrape = () => ScrapeAsync(With(site, new ClickAction { Selector = "#file" }));

        // Assert
        var error = await scrape.Assert.FailsWithAsync(ErrorCode.Unprocessable);
        error.Message.Should().Be(
            "The actions led to a file, which Crawlstone does not download. 1 of 1 actions had run.");
        site.Paths.Should().ContainSingle(path => path == "/file");
    }

    [Fact]
    public async Task Given_A_Page_That_Turns_Into_A_Download_After_The_Actions_The_Request_Fails()
    {
        // Arrange
        const string leaveOnScroll = "addEventListener('scroll', () => location.href = '/file', { once: true })";
        var file = SiteAnswers.Text("a,b", "text/csv").With("Content-Disposition", "attachment");
        var request = With(ActionSite().Answer("/file", file), new ScriptAction { Source = leaveOnScroll }) with
        {
            Formats = [new ScreenshotFormat { FullPage = true }]
        };

        // Act
        var scrape = () => ScrapeAsync(request);

        // Assert
        var error = await scrape.Assert.FailsWithAsync(ErrorCode.Unprocessable);
        error.Message.Should().Be(
            "The actions led to a file, which Crawlstone does not download. 1 of 1 actions had run.");
    }

    [Fact]
    public async Task Given_A_Click_To_A_Text_It_Is_The_Result_With_What_The_Actions_Made()
    {
        // Arrange
        var site = ActionSite().Answer("/next", SiteAnswers.Text("{ \"stock\": 3 }", "application/json"));

        // Act
        var result = await ScrapeAsync(With(site, new ScrapeAction(), new ClickAction { Selector = "#next" }));

        // Assert
        result.FinalUrl.Should().Be(site.Url("/next"));
        result.ContentType.Should().Be("application/json");
        result.Actions!.Scrapes.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_File_Instead_Of_A_Page_A_Warning_Says_That_No_Action_Ran()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Text("plain"));

        // Act
        var result = await ScrapeAsync(With(site, new PressAction { Key = "Enter" }));

        // Assert
        result.Warnings.Should().Contain("The address holds a file, so no action ran.");
        result.Actions.Should().BeNull();
    }

    [Theory]
    [InlineData(PostScrapeEndpoint.Route, """ "formats": ["screenshot"], "browser": { "actions": [ACTIONS] } """)]
    [InlineData(PostCompatScrapeEndpoint.Route, """ "formats": ["screenshot"], "actions": [ACTIONS] """)]
    public async Task Given_A_Post_With_A_Screenshot_And_Actions_Its_Files_Can_Be_Fetched(string route, string body)
    {
        // Arrange
        var actions = """{ "type": "click", "selector": "#greet" }, { "type": "screenshot" }, { "type": "pdf" }""";
        var url = ActionSite().Url("/");
        var sent = $$"""{ "url": "{{url}}", {{body.Replace("ACTIONS", actions)}} }""";
        var key = await IssueKeyAsync();

        // Act
        var posted = await Host.Scenario(scenario =>
        {
            scenario.Post.Text(sent).ToUrl(route);
            scenario.WithBearer(key.Secret);
            scenario.WithRequestHeader("content-type", "application/json");
        });

        // Assert
        var result = JsonNode.Parse(posted.ReadAsText())!;
        var document = result["data"] ?? result;
        var links = new[]
        {
            document["screenshot"]!,
            document["actions"]!["screenshots"]![0]!,
            document["actions"]!["pdfs"]![0]!
        };
        var addresses = links.Select(link => link is JsonValue value ? $"{value}" : $"{link["url"]}");

        foreach (var address in addresses)
        {
            address.Should().StartWith("http://localhost/files/");
            await Host.Scenario(scenario => scenario.Get.Url(new Uri(address).AbsolutePath));
        }
    }

    [Theory]
    [InlineData(PostScrapeEndpoint.Route, 50, 200)]
    [InlineData(PostScrapeEndpoint.Route, 51, 422)]
    [InlineData(PostCompatScrapeEndpoint.Route, 50, 200)]
    [InlineData(PostCompatScrapeEndpoint.Route, 51, 422)]
    public async Task Given_A_Nested_Script_Result_It_Is_Answered_Or_Refused(string route, int levels, int status)
    {
        // Arrange
        var key = await IssueKeyAsync();
        var body = BodyOf(route, $"let all = 1; for (let level = 0; level < {levels}; level++) all = [all]; all");

        // Act
        var answer = await Host.Scenario(scenario =>
        {
            scenario.Post.Text(body).ToUrl(route);
            scenario.WithBearer(key.Secret);
            scenario.WithRequestHeader("content-type", "application/json");
            scenario.StatusCodeShouldBe(status);
        });

        // Assert
        answer.ReadAsText().Contains($"nested more than {levels - 1} levels deep").Should().Be(status == 422);
    }

    [Theory]
    [InlineData(PostScrapeEndpoint.Route, @"JSON.rawJSON('""\\uD83D""')", 422, "is not valid Unicode")]
    [InlineData(PostScrapeEndpoint.Route, @"'a\0b'", 200, @"""a\u0000b""")]
    [InlineData(PostScrapeEndpoint.Route, "JSON.rawJSON('1e200000')", 200, "1e200000")]
    [InlineData(PostCompatScrapeEndpoint.Route, @"JSON.rawJSON('""\\uD83D""')", 422, "is not valid Unicode")]
    [InlineData(PostCompatScrapeEndpoint.Route, @"'a\0b'", 200, @"""a\u0000b""")]
    public async Task Given_An_Unusual_Script_Result_It_Is_Answered_Or_Refused(
        string route, string source, int status, string said)
    {
        // Arrange
        var key = await IssueKeyAsync();

        // Act
        var answer = await Host.Scenario(scenario =>
        {
            scenario.Post.Text(BodyOf(route, source)).ToUrl(route);
            scenario.WithBearer(key.Secret);
            scenario.WithRequestHeader("content-type", "application/json");
            scenario.StatusCodeShouldBe(status);
        });

        // Assert
        answer.ReadAsText().Should().Contain(said);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(60_000)]
    public async Task Given_An_Age_From_The_Cache_Alone_Actions_Are_Not_Answered_By_It(long minAge)
    {
        // Arrange
        var site = ActionSite();
        await ScrapeAsync(PageOf(site));
        var request = With(site, new PressAction { Key = "Tab" }) with
        {
            Cache = new CacheOptions { MinAgeMs = minAge }
        };

        // Act
        var scrape = () => ScrapeAsync(request);

        // Assert
        await scrape.Assert.FailsWithAsync(ErrorCode.NotCached);
    }

    // A scrape whose only action is the script, as each API writes it
    private string BodyOf(string route, string source)
    {
        var url = ActionSite().Url("/");
        var text = JsonSerializer.Serialize(source);

        return route == PostScrapeEndpoint.Route
            ? $$"""{ "url": "{{url}}", "browser": { "actions": [{ "type": "script", "source": {{text}} }] } }"""
            : $$"""{ "url": "{{url}}", "actions": [{ "type": "executeJavascript", "script": {{text}} }] }""";
    }

    private SiteHost ActionSite() => Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(ActionPage.Html));

    private static ScrapeRequest With(SiteHost site, params PageAction[] actions) =>
        PageOf(site) with
        {
            Browser = new BrowserOptions { Actions = actions }
        };

    private static ScrapeRequest PageOf(SiteHost site) =>
        new()
        {
            Url = site.Url("/")
        };

    private Task<IssuedApiKey> IssueKeyAsync() =>
        Host.Services
            .GetRequiredService<ApiKeyAdministration>()
            .IssueAsync(new IssueApiKey($"Actions {AggregateId}"), Member, Ct);

    private Task<ScrapeResult> ScrapeAsync(ScrapeRequest request) =>
        Host.Services.GetRequiredService<IScraper>().ScrapeAsync(request, Member, Ct);

    private async Task<byte[]> ReadFileAsync(BlobLink file)
    {
        var token = file.Url[(file.Url.LastIndexOf('/') + 1)..];
        await using var blob = await Host.Services.GetRequiredService<IBlobStore>().OpenAsync(token, Ct);
        using var content = new MemoryStream();
        await blob!.Content.CopyToAsync(content, Ct);

        return content.ToArray();
    }
}
