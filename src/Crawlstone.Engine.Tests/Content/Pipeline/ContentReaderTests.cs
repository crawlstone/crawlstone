using System.Text;
using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Content.Pipeline;
using Crawlstone.Engine.Content.Requests;
using Crawlstone.Engine.Content.Results;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Content.Support;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Content.Pipeline;

public class ContentReaderTests : UnitTestBase
{
    private const ContentNeeds Everything = ContentNeeds.Markdown
        | ContentNeeds.Html
        | ContentNeeds.RawHtml
        | ContentNeeds.Links
        | ContentNeeds.Images;

    private const string Page = """
        <title>Pumps</title><body><nav><a href="/">Home</a></nav>
        <main><h1 style="x">Pumps</h1><p class="lead">A <a href="more">pump</a> lifts water from the well.</p>
        <img src="/i.png" alt="pump"></main></body>
        """;

    private readonly ContentLimitsStub _limits = new();

    private readonly FakeTimeProvider _time = new();

    [Fact]
    public async Task Given_All_Parts_Wanted_Each_Comes_From_The_Main_Content()
    {
        // Act
        var content = await ReadAsync(ContentSources.Html(Page), new ContentOptions(), Everything);

        // Assert
        content.Markdown.Should().Be(
            "# Pumps\n\nA [pump](https://docs.example.test/guide/more) lifts water from the well.\n\n"
            + "![pump](https://docs.example.test/i.png)\n");
        content.Html.Should().StartWith("<main><h1>Pumps</h1><p>A <a href=");
        content.RawHtml.Should().Be(Page);
        content.Links.Should().ContainSingle();
        content.Images.Should().ContainSingle();
        content.DiscoveredLinks.Should().HaveCount(2);
    }

    [Theory]
    [InlineData(false, true, "A pump, ![big](https://docs.example.test/i.png), and more.\n\nSee docs.\n")]
    [InlineData(true, false, "A [pump](https://docs.example.test/p), , and more.\n\nSee [docs](https://docs.example.test/d).\n")]
    [InlineData(false, false, "A pump, , and more.\n\nSee docs.\n")]
    public async Task Given_No_Links_Or_Images_In_The_Markdown_The_Other_Parts_Keep_Them(
        bool links, bool images, string expected)
    {
        // Arrange
        var source = ContentSources.Html(
            """<p>A <a href="/p">pump</a>, <a href="/i"><img src="/i.png" alt="big"></a>, and more.</p><p>See <a href="/d">docs</a>.</p>""");
        var options = new ContentOptions
        {
            Markdown = new MarkdownOptions
            {
                IncludeLinks = links,
                IncludeImages = images
            }
        };

        // Act
        var content = await ReadAsync(source, options, Everything);

        // Assert
        content.Markdown.Should().Be(expected);
        content.Html.Should().ContainAll("<a href", "<img");
        content.Links.Should().HaveCount(3);
        content.Images.Should().ContainSingle();
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    [InlineData(false, false, true)]
    public async Task Given_An_Image_In_The_Page_Itself_The_Html_Keeps_It_When_Asked(
        bool removes, bool keepsInHtml, bool isInHtml)
    {
        // Arrange
        const string data = "data:image/png;base64,AA==";
        var source = ContentSources.Html($"<p>A pump <img src=\"{data}\" alt=\"big\"> is here.</p>");
        var options = new ContentOptions
        {
            RemoveBase64Images = removes,
            Base64ImagesInHtml = keepsInHtml
        };

        // Act
        var content = await ReadAsync(source, options, Everything);

        // Assert
        content.Html!.Contains(data, StringComparison.Ordinal).Should().Be(isInHtml);
        content.Markdown!.Contains(data, StringComparison.Ordinal).Should().Be(!removes);
        content.Markdown.Should().Contain("big");
    }

    [Fact]
    public async Task Given_A_Decorative_Image_It_Is_Left_Out_Of_The_Markdown_Alone()
    {
        // Arrange
        var source = ContentSources.Html("<p>A pump.</p><img src=\"/wave.png\" alt=\"\">");

        // Act
        var content = await ReadAsync(source, new ContentOptions(), Everything);

        // Assert
        content.Markdown.Should().Be("A pump.\n");
        content.Images.Should().ContainSingle(image => image.Url == "https://docs.example.test/wave.png");
    }

    [Fact]
    public async Task Given_A_Page_Without_Marked_Content_The_Html_Holds_No_Body()
    {
        // Arrange
        var source = ContentSources.Html("<nav>Menu</nav><div><p>A short page.</p></div>");

        // Act
        var content = await ReadAsync(source, new ContentOptions(), Everything);

        // Assert
        content.Html.Should().Be("<div><p>A short page.</p></div>");
    }

    [Fact]
    public async Task Given_Contacts_Wanted_They_Come_From_The_Main_Content()
    {
        // Arrange
        var source = ContentSources.Html(
            "<main><h1>Pumps</h1><p>Call +43 512 123456 or write to a@example.at</p></main><footer>b@example.at</footer>");

        // Act
        var content = await ReadAsync(source, new(), ContentNeeds.Emails | ContentNeeds.PhoneNumbers);

        // Assert
        content.Emails.Should().Equal("a@example.at");
        content.PhoneNumbers.Should().Equal("+43512123456");
    }

    [Fact]
    public async Task Given_Contacts_Wanted_Of_A_Text_File_They_Are_There()
    {
        // Arrange
        var source = ContentSources.Of("a@example.at, +43 512 123456"u8.ToArray(), "text/plain");

        // Act
        var content = await ReadAsync(source, new(), ContentNeeds.Emails | ContentNeeds.PhoneNumbers);

        // Assert
        content.Emails.Should().Equal("a@example.at");
        content.PhoneNumbers.Should().Equal("+43512123456");
    }

    [Fact]
    public async Task Given_Attributes_Wanted_They_Come_From_The_Whole_Page_As_It_Has_Them()
    {
        // Arrange
        var options = new ContentOptions
        {
            Attributes =
            [
                new AttributeSelector { Selector = "nav a, main a", Attribute = "href" },
                new AttributeSelector { Selector = "main > p", Attribute = "id" }
            ]
        };

        // Act
        var content = await ReadAsync(ContentSources.Html(Page), options, ContentNeeds.Attributes);

        // Assert
        content.Attributes.Should().HaveCount(2);
        content.Attributes[0].Values.Should().Equal("/", "more");
        content.Attributes[1].Values.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Nothing_Wanted_Only_Metadata_And_Discovered_Links_Are_Made()
    {
        // Act
        var content = await ReadAsync(ContentSources.Html(Page), new ContentOptions(), ContentNeeds.Nothing);

        // Assert
        content.Markdown.Should().BeNull();
        content.Html.Should().BeNull();
        content.Links.Should().BeEmpty();
        content.Metadata.Title.Should().Be("Pumps");
        content.DiscoveredLinks.Should().HaveCount(2);
    }

    [Fact]
    public async Task Given_The_Whole_Page_Wanted_The_Menu_Stays()
    {
        // Arrange
        var options = new ContentOptions { MainOnly = false };

        // Act
        var content = await ReadAsync(ContentSources.Html(Page), options);

        // Assert
        content.Markdown.Should().StartWith("[Home](https://docs.example.test/)");
    }

    [Theory]
    [InlineData("<p>By <a class=\"by\">Ada</a> and</p><p><small class=\"by\">Jane</small></p>", "Ada\n\nJane\n")]
    [InlineData("<h2 class=\"by\">Ada</h2><p>and</p><p class=\"by\">Jane</p>", "## Ada\n\nJane\n")]
    [InlineData("<table><tr><td class=\"by\">Ada</td><td class=\"by\">Jane</td></tr></table>", "Ada\n\nJane\n")]
    [InlineData("<address class=\"by\">Ada</address><p>and</p><address class=\"by\">Jane</address>", "Ada\n\nJane\n")]
    public async Task Given_Includes_Their_Matches_Stand_Apart(string html, string expected)
    {
        // Arrange
        var options = new ContentOptions { Include = [".by"] };

        // Act
        var content = await ReadAsync(ContentSources.Html(html), options);

        // Assert
        content.Markdown.Should().Be(expected);
    }

    [Fact]
    public async Task Given_An_Include_Without_A_Match_The_Content_Is_Empty_With_A_Warning()
    {
        // Arrange
        var options = new ContentOptions { Include = [".absent"] };

        // Act
        var content = await ReadAsync(ContentSources.Html(Page), options);

        // Assert
        content.Markdown.Should().BeEmpty();
        content.Warnings.Should().ContainSingle();
    }

    [Theory]
    [InlineData("application/json", "{\"a\":\"```\"}", "````json\n{\"a\":\"```\"}\n````\n")]
    [InlineData("application/xml", "<a/>", "```xml\n<a/>\n```\n")]
    [InlineData("text/plain", "one\r\ntwo", "one\ntwo\n")]
    public async Task Given_Text_That_Is_No_Html_It_Is_Fenced_Or_Passed_Through(
        string contentType, string body, string expected)
    {
        // Act
        var content = await ReadAsync(
            ContentSources.Of(Encoding.UTF8.GetBytes(body), contentType), new ContentOptions());

        // Assert
        content.Markdown.Should().Be(expected);
    }

    [Fact]
    public async Task Given_A_Page_With_A_Nul_No_Part_Of_It_Holds_One()
    {
        // Arrange
        var source = ContentSources.Html("<title>Pu\0mps</title><main><p>A pu\0mp.</p></main>");

        // Act
        var content = await ReadAsync(source, new ContentOptions(), Everything);

        // Assert
        content.Html.Should().Be("<main><p>A pump.</p></main>");
        content.RawHtml.Should().Be("<title>Pumps</title><main><p>A pump.</p></main>");
        content.Markdown.Should().Be("A pump.\n");
        content.Metadata.Title.Should().Be("Pumps");
    }

    [Fact]
    public async Task Given_Text_With_A_Nul_Its_Markdown_Holds_None()
    {
        // Arrange
        var source = ContentSources.Of("one\0 two"u8.ToArray(), "text/plain");

        // Act
        var content = await ReadAsync(source, new ContentOptions());

        // Assert
        content.Markdown.Should().Be("one two\n");
    }

    [Theory]
    [InlineData("application/pdf", 8, ErrorCode.Unprocessable)]
    [InlineData("image/png", 8, ErrorCode.Unprocessable)]
    [InlineData("text/html", ContentReader.MaxBodyBytes + 1, ErrorCode.TooLarge)]
    public async Task Given_A_Body_It_Cannot_Take_The_Read_Fails(string contentType, int bytes, ErrorCode code)
    {
        // Arrange
        var source = ContentSources.Of(new byte[bytes], contentType);

        // Act
        var thrown = await Record.ExceptionAsync(() => ReadAsync(source, new ContentOptions()));

        // Assert
        thrown.Should().BeOfType<CrawlstoneException>();
        ((CrawlstoneException)thrown!).Error.Code.Should().Be(code);
    }

    [Theory]
    [InlineData("text/html", "<!--%PDF- --><p>A pump.</p>")]
    [InlineData("text/plain", "PK\u0003\u0004 and what follows it")]
    public async Task Given_A_Page_With_The_Mark_Of_A_Document_It_May_Be_No_Larger_Than_A_Page(
        string contentType, string start)
    {
        // Arrange
        var body = new byte[ContentReader.MaxBodyBytes + 1];
        Encoding.UTF8.GetBytes(start, body);

        // Act
        var thrown = await Record.ExceptionAsync(
            () => ReadAsync(ContentSources.Of(body, contentType), new ContentOptions()));

        // Assert
        thrown.Should().BeOfType<CrawlstoneException>();
        ((CrawlstoneException)thrown!).Error.Code.Should().Be(ErrorCode.TooLarge);
    }

    [Fact]
    public async Task Given_More_Markdown_Than_The_Limit_It_Is_Cut_With_A_Warning()
    {
        // Arrange
        _limits.CurrentValue.MaxMarkdownMegabytes = 1;
        var html = string.Concat(Enumerable.Repeat($"<p>{new string('a', 1_000)}</p>", 1_200));

        // Act
        var content = await ReadAsync(ContentSources.Html(html), new ContentOptions());

        // Assert
        content.Markdown!.Length.Should().BeLessThanOrEqualTo(1024 * 1024);
        content.Warnings.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_Html_Longer_Than_One_Part_May_Be_It_Is_Left_Out_With_A_Warning()
    {
        // Arrange
        var html = new string('&', PageBudget.MaxWritten / "&amp;".Length + 1);

        // Act
        var content = await ReadAsync(ContentSources.Html(html), new ContentOptions(), ContentNeeds.Html);

        // Assert
        content.Html.Should().BeNull();
        content.Warnings.Should().ContainSingle(warning => warning.StartsWith("The HTML was left out"));
    }

    // A megabyte of blank code lines, each of which starts with the marks of ten quotes
    [Fact]
    public async Task Given_Markdown_Longer_Than_One_Part_May_Be_It_Is_Left_Out_With_A_Warning()
    {
        // Arrange
        var quotes = string.Concat(Enumerable.Repeat("<blockquote>", 10));
        var html = $"{quotes}<pre>a{new string('\n', 1_100_000)}b</pre>";

        // Act
        var content = await ReadAsync(ContentSources.Html(html), new ContentOptions(), Everything);

        // Assert
        content.Markdown.Should().BeNull();
        content.Html.Should().NotBeNull();
        content.Warnings.Should().ContainSingle(warning => warning.StartsWith("The Markdown was left out"));
    }

    [Fact]
    public async Task Given_Code_Of_Countless_Lines_In_A_Table_They_Are_Joined_With_A_Warning()
    {
        // Arrange
        var lines = string.Concat(Enumerable.Repeat("w\n", PageBudget.MaxAddedNodes / 2));
        var html = $"<table><tr><th>A</th><th>B</th></tr><tr><td>a</td><td><pre>{lines}</pre></td></tr></table>";

        // Act
        var content = await ReadAsync(ContentSources.Html(html), new ContentOptions());

        // Assert
        content.Markdown.Should().Contain("| a | `w w w ");
        content.Warnings.Should().ContainSingle(warning => warning.StartsWith("Code of many lines"));
    }

    [Fact]
    public async Task Given_The_Time_Runs_Out_While_A_Page_Is_Read_The_Work_Stops()
    {
        // Arrange
        var html = string.Concat(Enumerable.Repeat("<div><p>some <b>words</b></p></div>", 60_000));
        var reading = ReadAsync(ContentSources.Html(html), new ContentOptions());

        // Act
        _time.Advance(ContentReader.PageTimeLimit);
        var thrown = await Record.ExceptionAsync(() => reading);

        // Assert
        thrown.Should().BeOfType<CrawlstoneException>();
        ((CrawlstoneException)thrown!).Error.Code.Should().Be(ErrorCode.Timeout);
    }

    private Task<PageContent> ReadAsync(
        FetchedPage source, ContentOptions options, ContentNeeds needs = ContentNeeds.Markdown) =>
        ContentReaders.New(_time, _limits).ReadAsync(source, options, needs, Ct);
}
