using System.Net;
using System.Net.Sockets;
using System.Text;
using Crawlstone.Engine.Content.Documents;
using Crawlstone.Engine.Content.Documents.Excel;
using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Content.Pipeline;
using Crawlstone.Engine.Content.Requests;
using Crawlstone.Engine.Content.Results;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Content.Documents.Support;
using Crawlstone.Engine.Tests.Content.Support;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Content.Documents;

// Each document goes through the process that reads it, as in the app
public class DocumentReadingTests : UnitTestBase
{
    private const string Pdf = "application/pdf";

    private readonly ContentLimitsStub _limits = new();

    [Fact]
    public async Task Given_A_Pdf_It_Becomes_The_Content_Of_A_Page()
    {
        // Arrange
        var pdf = new PdfSources()
            .Information("Pump manual", "Jo Example")
            .Line("Pump manual", 80, size: 22)
            .Line("Read the guide before you start with any of the work.", 120)
            .Link("/guide", 120, 70, 145)
            .Build();

        // Act
        var content = await ReadAsync(pdf, needs: ContentSources.CleanedParts | ContentNeeds.RawHtml);

        // Assert
        content.Markdown.Should().Be(
            "# Pump manual\n\n[Read the guide](https://docs.example.test/guide) before you start with any of the work.\n");
        content.Html.Should().StartWith("<h1>Pump manual</h1>");
        content.RawHtml.Should().BeNull();
        content.Links.Should().ContainSingle();
        content.DiscoveredLinks.Should().Equal(new Uri("https://docs.example.test/guide"));
        content.Metadata.Title.Should().Be("Pump manual");
        content.Metadata.PageCount.Should().Be(1);
        content.Warnings.Should().Equal("A document has no raw HTML.");
    }

    [Fact]
    public async Task Given_A_Pdf_With_A_Nul_In_Its_Title_The_Title_Holds_None()
    {
        // Arrange
        var pdf = new PdfSources()
            .Information("Pump\0 manual", "Jo Example")
            .Line("Read the guide.", 80)
            .Build();

        // Act
        var content = await ReadAsync(pdf);

        // Assert
        content.Metadata.Title.Should().Be("Pump manual");
    }

    [Theory]
    [InlineData("text/html")]
    [InlineData("application/octet-stream")]
    [InlineData(null)]
    public async Task Given_A_Word_Document_Under_Any_Type_It_Is_Read_As_One(string? contentType)
    {
        // Arrange
        var word = WordSources.Of(WordSources.Styled(WordSources.Heading, "Die Pumpe"), WordSources.Text("Text"));

        // Act
        var content = await ReadAsync(word, contentType);

        // Assert
        content.Markdown.Should().Be("# Die Pumpe\n\nText\n");
    }

    [Fact]
    public async Task Given_A_Workbook_Of_One_Long_Column_It_Is_Cut_Instead_Of_Refused()
    {
        // Arrange
        var rows = Enumerable
            .Range(0, ExcelParser.MaxCells + 1)
            .Select(_ => ExcelSources.Row(ExcelSources.Text("x")))
            .ToArray();

        // Act
        var content = await ReadAsync(ExcelSources.Of(("Long", rows)), contentType: null);

        // Assert
        content.Markdown!.Count(character => character == 'x').Should().Be(ExcelParser.MaxCells);
        content.Warnings.Should().Equal($"Only the first {ExcelParser.MaxCells} cells of the workbook were read.");
    }

    [Fact]
    public async Task Given_A_Page_That_Is_Sent_As_A_Pdf_It_Is_Read_As_A_Page()
    {
        // Arrange
        var page = Encoding.UTF8.GetBytes("<!doctype html><h1>Sign in</h1><p>To see this file.");

        // Act
        var content = await ReadAsync(page);

        // Assert
        content.Markdown.Should().Be("# Sign in\n\nTo see this file.\n");
    }

    [Fact]
    public async Task Given_A_Hundred_Pages_Each_Is_Read()
    {
        // Arrange
        const int pages = 100;
        var pdf = new PdfSources();

        for (var page = 1; page <= pages; page++)
        {
            if (page > 1) pdf.Page();
            pdf.Lines(100, PdfSources.Left, [.. Enumerable.Repeat($"The text of the page mark{page}x of this book.", 40)]);
        }

        // Act
        var content = await ReadAsync(pdf.Build());

        // Assert
        Enumerable
            .Range(1, pages)
            .Should().OnlyContain(page => content.Markdown!.Contains($"mark{page}x"));
        content.Warnings.Should().BeEmpty();
    }

    [Theory]
    [InlineData(3, 500, 3)]
    [InlineData(null, 2, 2)]
    [InlineData(5, 2, 2)]
    public async Task Given_A_Hundred_Thousand_Pages_Only_As_Many_As_Allowed_Are_Read(int? asked, int allowed, int read)
    {
        // Arrange
        _limits.CurrentValue.MaxDocumentPages = allowed;
        var options = new DocumentOptions { MaxPages = asked };

        // Act
        var content = await ReadAsync(RawPdf.ManyPages(100_000), documents: options);

        // Assert
        content.Metadata.PageCount.Should().Be(100_000);
        content.Warnings.Should().Equal($"Only the first {read} of 100000 pages were read.");
    }

    [Fact]
    public async Task Given_Page_Markers_Each_Stands_Where_The_First_Block_Of_Its_Page_Begins()
    {
        // Arrange
        var pdf = new PdfSources()
            .Lines(100, PdfSources.Left, "The first page has a sentence that goes on", "until the end of its last line and further")
            .Page()
            .Lines(100, PdfSources.Left, "on the second one, where it ends.")
            .Page()
            .Line("Forged <!-- page 9 --> mark.", 100)
            .Page()
            .Line("The last page.", 100)
            .Build();
        var options = new DocumentOptions { PageMarkers = true };

        // Act
        var content = await ReadAsync(pdf, documents: options);
        var plain = await ReadAsync(pdf);

        // Assert
        var parts = content.Markdown!.Split("\n\n---\n\n");
        parts.Should().HaveCount(3);
        parts[0].Should().EndWith("on the second one, where it ends.");
        parts[1].Should().StartWith("<!-- page 3 -->\n\nForged");
        parts[1].Should().NotContain("---");
        parts[2].Should().Be("<!-- page 4 -->\n\nThe last page.\n");
        content.Html.Should().Contain("<!-- page 3 -->");
        content.Html.Should().NotContain("\uFFFE");
        plain.Markdown.Should().Be(
            content.Markdown.Replace("---\n\n<!-- page 3 -->\n\n", "").Replace("---\n\n<!-- page 4 -->\n\n", ""));
        content.Pages.Should().BeNull();
    }

    [Fact]
    public void Given_The_Signs_Of_A_Page_Mark_A_Document_Loses_Them() =>
        new DocumentHtml().Text("\uFFFE9\uFFFE").ToString().Should().Be("9");

    [Fact]
    public async Task Given_Pages_Each_Comes_By_Itself_Also_One_Without_Text()
    {
        // Arrange
        var pdf = new PdfSources()
            .Line("The first page.", 100)
            .Page()
            .Page()
            .Line("The third page.", 100)
            .Page()
            .Line("The fourth page.", 100)
            .Build();
        var options = new DocumentOptions { Pages = true, MaxPages = 3 };

        // Act
        var content = await ReadAsync(pdf, documents: options);

        // Assert
        content.Pages.Should().Equal(
            new DocumentPage(1, "The first page.\n"),
            new DocumentPage(2, ""),
            new DocumentPage(3, "The third page.\n"));
        content.Markdown.Should().Be("The first page.\n\nThe third page.\n");
    }

    [Fact]
    public async Task Given_Documents_Are_Not_To_Be_Read_The_Answer_Says_So()
    {
        // Arrange
        var options = new DocumentOptions { Parse = false };

        // Act
        var error = await ErrorOfAsync(RawPdf.OnePage(RawPdf.Text), options);

        // Assert
        error.Code.Should().Be(ErrorCode.Unprocessable);
        error.Message.Should().Contain("PDF");
    }

    [Fact]
    public async Task Given_A_Document_That_Comes_Back_Unread_Nothing_Is_Made_Of_It()
    {
        // Arrange
        var options = new DocumentOptions { Parse = false, ReturnUnread = true };

        // Act
        var content = await ReadAsync(RawPdf.OnePage(RawPdf.Text), documents: options);

        // Assert
        content.IsUnread.Should().BeTrue();
        content.Markdown.Should().BeNull();
        content.Warnings.Should().Equal("The page is a PDF, which was not to be read.");
    }

    [Theory]
    [InlineData(ContentNeeds.Bytes, 0)]
    [InlineData(ContentNeeds.Bytes | ContentNeeds.Markdown, 1)]
    public async Task Given_The_Bytes_Are_Wanted_A_Damaged_Document_Is_No_Failure(ContentNeeds needs, int warnings)
    {
        // Act
        var content = await ReadAsync("%PDF-1.7 broken"u8.ToArray(), needs: needs);

        // Assert
        content.IsUnread.Should().BeTrue();
        content.Warnings.Should().HaveCount(warnings);
    }

    [Theory]
    [MemberData(nameof(Hostile))]
    public async Task Given_A_Hostile_Document_The_Read_Fails_And_The_Next_One_Works(
        string name, Func<byte[]> document, ErrorCode code)
    {
        // Arrange
        _limits.CurrentValue.ParallelDocuments = 1;
        using var reader = ContentReaders.New(TimeProvider.System, _limits);

        // Act
        var thrown = await Record.ExceptionAsync(() => ReadAsync(reader, document()));
        var next = await ReadAsync(reader, RawPdf.OnePage(RawPdf.Text));

        // Assert
        thrown.Should().BeOfType<CrawlstoneException>(name);
        ((CrawlstoneException)thrown!).Error.Code.Should().Be(code, ((CrawlstoneException)thrown!).Error.Message);
        next.Markdown.Should().Be("Hello pump world\n");
    }

    public static TheoryData<string, Func<byte[]>, ErrorCode> Hostile() =>
        new()
        {
            { "function", HostileDocuments.LoopingFunction, ErrorCode.Unprocessable },
            { "page tree", () => RawPdf.LoopingPageTree(1_500), ErrorCode.TooLarge },
            { "arrays", HostileDocuments.NestedArrays, ErrorCode.Unprocessable },
            { "packed pdf", () => HostileDocuments.PackedPdf(210), ErrorCode.TooLarge },
            { "runs", () => HostileDocuments.PackedRuns(210), ErrorCode.TooLarge },
            { "lzw", () => HostileDocuments.PackedLzw(210), ErrorCode.TooLarge },
            { "packed twice", () => HostileDocuments.PackedTwice(210), ErrorCode.TooLarge },
            {
                "long line",
                () => HostileDocuments.LongLine("/FlateDecode", "/Predictor 12 /Columns 1000000000"),
                ErrorCode.TooLarge
            },
            {
                "long fax",
                () => HostileDocuments.LongLine("/CCITTFaxDecode", "/K -1 /Columns 80000 /Rows 80000"),
                ErrorCode.TooLarge
            },
            {
                "font too long",
                () => HostileDocuments.PictureWithFont(PdfPackings.LzwSpaces(210), "/LZWDecode"),
                ErrorCode.TooLarge
            },
            {
                "font out of memory",
                () => HostileDocuments.PictureWithFont(
                    PdfPackings.Flate(PdfPackings.LzwWithoutClear(30_000_000)), "/FlateDecode /LZWDecode"),
                ErrorCode.TooLarge
            },
            { "password", RawPdf.Encrypted, ErrorCode.Unprocessable },
            { "cut pdf", () => RawPdf.OnePage(RawPdf.Text)[..60], ErrorCode.Unprocessable },
            { "unpacked word", () => HostileDocuments.PackedWord(210), ErrorCode.TooLarge },
            { "long part", () => HostileDocuments.PackedWord(70), ErrorCode.TooLarge },
            { "nested word", () => HostileDocuments.NestedWord(20_000), ErrorCode.Unprocessable },
            { "entities", HostileDocuments.ExpandingWord, ErrorCode.Unprocessable },
            { "cut word", () => WordSources.Of(WordSources.Text("Text"))[..^200], ErrorCode.Unprocessable },
            { "old office", () => [0xd0, 0xcf, 0x11, 0xe0, 0xa1, 0xb1, 0x1a, 0xe1], ErrorCode.Unprocessable },
            { "large", () => [.. "%PDF-"u8, .. new byte[ContentReader.MaxDocumentBytes]], ErrorCode.TooLarge }
        };

    [Theory]
    [InlineData("word/document.bin", "<Override PartName=\"/word/document.bin\" ContentType=\"{0}\"/>", 1)]
    [InlineData("word/document", "<Override PartName=\"/word/document\" ContentType=\"{0}\"/>", 1)]
    [InlineData("word/document.xml", "<Default Extension=\"xml\" ContentType=\"text/plain\"/>", 1)]
    [InlineData("word/document.bin", "<Default Extension=\"BIN\" ContentType=\"{0}\"/>", 1)]
    [InlineData("word/document.XML", "<Default Extension=\"xml\" ContentType=\"{0}\"/>", 1)]
    [InlineData("word/document.xml", "<Default Extension=\"xml\" ContentType=\"{0}\"/>", 3)]
    public async Task Given_A_Word_Document_That_Is_Nested_Too_Deeply_It_Is_Refused_Under_Any_Name_And_Type(
        string name, string declaration, int pieces)
    {
        // Arrange
        var word = new WordPackage
        {
            Name = name,
            Pieces = pieces,
            Document = HostileDocuments.NestedText(2_000),
            Declaration = string.Format(declaration, WordPackage.MainType)
        };

        // Act
        var error = await ErrorOfAsync(word.Build(), new DocumentOptions());

        // Assert
        error.Message.Should().Be("The document is nested too deeply.");
    }

    [Fact]
    public async Task Given_A_Word_Document_Of_Another_Name_And_In_Pieces_It_Is_Read()
    {
        // Arrange
        var word = new WordPackage
        {
            Name = "word/document.bin",
            Pieces = 3,
            Document = HostileDocuments.Word("<w:p><w:r><w:t>Hello pump world</w:t></w:r></w:p>"),
            Declaration = $"<Default Extension=\"bin\" ContentType=\"{WordPackage.MainType}\"/>"
        };

        // Act
        var content = await ReadAsync(word.Build());

        // Assert
        content.Markdown.Should().Be("Hello pump world\n");
    }

    [Fact]
    public async Task Given_A_Long_Part_Of_Another_Name_It_Is_Too_Large()
    {
        // Arrange
        var word = new WordPackage
        {
            Name = "word/document.bin",
            Document = HostileDocuments.Word("<w:p></w:p>"),
            Spaces = 70,
            Declaration = $"<Default Extension=\"bin\" ContentType=\"{WordPackage.MainType}\"/>"
        };

        // Act
        var error = await ErrorOfAsync(word.Build(), new DocumentOptions());

        // Assert
        error.Code.Should().Be(ErrorCode.TooLarge);
    }

    [Fact]
    public async Task Given_A_Document_That_Takes_Too_Long_It_Is_Stopped_And_Its_Place_Is_Free()
    {
        // Arrange
        _limits.CurrentValue.ParallelDocuments = 1;
        var time = new FakeTimeProvider();
        using var reader = ContentReaders.New(time, _limits);

        // Act
        var endless = ReadAsync(reader, HostileDocuments.DrawingsWithinDrawings());
        time.Advance(ContentReader.DocumentTimeLimit);
        var thrown = await Record.ExceptionAsync(() => endless);
        var next = await ReadAsync(reader, RawPdf.OnePage(RawPdf.Text));

        // Assert
        ((CrawlstoneException)thrown!).Error.Code.Should().Be(ErrorCode.Timeout);
        next.Markdown.Should().Be("Hello pump world\n");
    }

    [Fact]
    public async Task Given_A_Word_Document_That_Names_Other_Files_None_Is_Fetched()
    {
        // Arrange
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var word = HostileDocuments.WordThatNames($"http://{listener.LocalEndpoint}/file");

        // Act
        var content = await ReadAsync(word);

        // Assert
        content.Markdown.Should().Be("Hello pump world\n");
        listener.Pending().Should().BeFalse();
    }

    private async Task<PageContent> ReadAsync(
        byte[] body,
        string? contentType = Pdf,
        DocumentOptions? documents = null,
        ContentNeeds needs = ContentSources.CleanedParts)
    {
        using var reader = ContentReaders.New(TimeProvider.System, _limits);
        var options = new ContentOptions { Documents = documents ?? new DocumentOptions() };

        return await reader.ReadAsync(ContentSources.Of(body, contentType), options, needs, Ct);
    }

    private static Task<PageContent> ReadAsync(ContentReader reader, byte[] body) =>
        reader.ReadAsync(ContentSources.Of(body, Pdf), new ContentOptions(), ContentSources.CleanedParts, Ct);

    private async Task<CrawlstoneError> ErrorOfAsync(byte[] body, DocumentOptions options)
    {
        var thrown = await Record.ExceptionAsync(() => ReadAsync(body, documents: options));
        return ((CrawlstoneException)thrown!).Error;
    }
}
