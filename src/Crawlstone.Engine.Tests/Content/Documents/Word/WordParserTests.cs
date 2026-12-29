using Crawlstone.Engine.Content.Documents;
using Crawlstone.Engine.Content.Documents.Word;
using Crawlstone.Engine.Tests.Content.Documents.Support;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace Crawlstone.Engine.Tests.Content.Documents.Word;

public class WordParserTests : UnitTestBase
{
    private const string Address = "https://docs.example.test/guide";

    [Fact]
    public void Given_Styles_In_Another_Language_Headings_Follow_Their_Outline_Level()
    {
        // Arrange
        var document = WordSources.Of(
            WordSources.Styled(WordSources.Heading, "Die Pumpe"),
            WordSources.Text("Sie bewegt Wasser."),
            WordSources.Styled(WordSources.OwnHeading, "Der Motor"),
            WordSources.Styled("Kreis", "A style based on itself is text."));

        // Act
        var markdown = Parse(document).Markdown;

        // Assert
        markdown.Should().Be(
            """
            # Die Pumpe

            Sie bewegt Wasser.

            # Der Motor

            A style based on itself is text.

            """);
    }

    [Fact]
    public void Given_Lists_Their_Items_Nest_And_Count_As_Word_Counts()
    {
        // Arrange
        var document = WordSources.Of(
            WordSources.Item(WordSources.Numbers, 0, "one"),
            WordSources.Item(WordSources.Bullets, 1, "within one"),
            WordSources.Item(WordSources.Numbers, 0, "two"),
            WordSources.Text("Text between them."),
            WordSources.Item(WordSources.Numbers, 0, "three"),
            WordSources.Text("Text again."),
            WordSources.Item(WordSources.Restarted, 0, "five"));

        // Act
        var markdown = Parse(document).Markdown;

        // Assert
        markdown.Should().Be(
            """
            1. one
               - within one
            2. two

            Text between them.

            3. three

            Text again.

            5. five

            """);
    }

    [Fact]
    public void Given_Numbers_Of_More_Than_One_Level_They_Are_Written_Out()
    {
        // Arrange
        var document = WordSources.Of(
            WordSources.Item(WordSources.Chapters, 0, "The pump"),
            WordSources.Item(WordSources.Chapters, 1, "The motor"),
            WordSources.Item(WordSources.Chapters, 1, "The wheel"));

        // Act
        var html = Parse(document).Html;

        // Assert
        html.Should().Contain("<li>1.1 The motor");
        html.Should().Contain("<li>1.2 The wheel");
    }

    [Fact]
    public void Given_A_Table_Merged_Cells_Are_Repeated_Where_They_Reach()
    {
        // Arrange
        var table = new Table(
            new TableRow(WordSources.Cell("Part"), WordSources.Cell("Price", new GridSpan { Val = 2 })),
            new TableRow(
                WordSources.Cell("Motor", new VerticalMerge { Val = MergedCellValues.Restart }),
                WordSources.Cell("small"),
                WordSources.Cell("120")),
            new TableRow(WordSources.Cell("", new VerticalMerge()), WordSources.Cell("large"), WordSources.Cell("180")),
            new TableRow(
                new TableRowProperties(new GridBefore { Val = 1 }), WordSources.Cell("sum"), WordSources.Cell("300")));

        // Act
        var markdown = Parse(WordSources.Of(table)).Markdown;

        // Assert
        markdown.Should().Be(
            """
            | Part | Price |  |
            | --- | --- | --- |
            | Motor | small | 120 |
            | Motor | large | 180 |
            |  | sum | 300 |

            """);
    }

    [Fact]
    public void Given_A_Large_First_Letter_It_Stands_In_Its_Word()
    {
        // Arrange
        var frame = new FrameProperties { DropCap = DropCapLocationValues.Drop, Lines = 3 };
        var letter = new Paragraph(new ParagraphProperties(frame), WordSources.Words("D"));
        var alone = (Paragraph)letter.CloneNode(true);

        // Act
        var markdown = Parse(WordSources.Of(letter, WordSources.Text("rop the pump."), alone)).Markdown;

        // Assert
        markdown.Should().Be("Drop the pump.\n\nD\n");
    }

    [Fact]
    public void Given_A_Large_First_Letter_That_Is_A_Word_Its_Space_Stays()
    {
        // Arrange
        var frame = new FrameProperties { DropCap = DropCapLocationValues.Drop, Lines = 3 };
        var letter = new Paragraph(new ParagraphProperties(frame), WordSources.Words("A"));

        // Act
        var markdown = Parse(WordSources.Of(letter, WordSources.Text(" man walked in."))).Markdown;

        // Assert
        markdown.Should().Be("A man walked in.\n");
    }

    [Fact]
    public void Given_Struck_Text_It_Is_Written_As_Struck()
    {
        // Arrange
        var document = WordSources.Of(
            WordSources.Line(
                WordSources.Words("It costs "),
                WordSources.Words("120 ", new Strike()),
                WordSources.Words("90", new DoubleStrike(), new Bold()),
                WordSources.Words(" 80.", new Strike { Val = false })));

        // Act
        var markdown = Parse(document).Markdown;

        // Assert
        markdown.Should().Be("It costs ~~120~~ **~~90~~** 80.\n");
    }

    [Fact]
    public void Given_Tracked_Changes_The_Text_Reads_As_If_They_Were_Accepted()
    {
        // Arrange
        var deleted = new DeletedRun(new Run(new DeletedText("never ")));
        var inserted = new InsertedRun(WordSources.Words("always "));
        var document = WordSources.Of(
            WordSources.Line(WordSources.Words("It is "), deleted, inserted, WordSources.Words("safe.")));

        // Act
        var markdown = Parse(document).Markdown;

        // Assert
        markdown.Should().Be("It is always safe.\n");
    }

    [Fact]
    public void Given_Text_In_Many_Runs_Emphasis_Spans_Them_And_Leaves_Out_The_Space()
    {
        // Arrange
        var document = WordSources.Of(
            WordSources.Line(
                WordSources.Words("Do "),
                WordSources.Words("no", new Bold()),
                WordSources.Words("t ", new Bold()),
                WordSources.Words("open", new Bold { Val = false }),
                WordSources.Words("secret", new Vanish())));

        // Act
        var markdown = Parse(document).Markdown;

        // Assert
        markdown.Should().Be("Do **not** open\n");
    }

    [Fact]
    public void Given_A_Link_Or_The_Field_Of_One_The_Words_Carry_The_Address()
    {
        // Arrange
        var link = new Hyperlink(WordSources.Words("guide"))
        {
            Id = "link"
        };
        var document = WordSources.Of(
            main => main.AddHyperlinkRelationship(new Uri(Address), isExternal: true, "link"),
            WordSources.Line(link),
            WordSources.Line(
                Mark(FieldCharValues.Begin),
                new Run(new FieldCode($" HYPERLINK \"{Address}\" ")),
                Mark(FieldCharValues.Separate),
                WordSources.Words("field"),
                Mark(FieldCharValues.End)));

        // Act
        var markdown = Parse(document).Markdown;

        // Assert
        markdown.Should().Be($"[guide]({Address})\n\n[field]({Address})\n");
    }

    [Fact]
    public void Given_Notes_And_Heads_The_Notes_Come_Last_And_The_Heads_Are_Left_Out()
    {
        // Arrange
        var document = WordSources.Of(
            AddNoteAndHead,
            WordSources.Line(WordSources.Words("Close it"), new Run(new FootnoteReference { Id = 7 })),
            WordSources.Text("Then go."));

        // Act
        var markdown = Parse(document).Markdown;

        // Assert
        markdown.Should().Be("Close it[1]\n\nThen go.\n\n[1] With the valve.\n");
    }

    [Fact]
    public void Given_Properties_They_Become_Metadata()
    {
        // Act
        var metadata = Parse(WordSources.Of(WordSources.Text("Text"))).Metadata;

        // Assert
        metadata.Title.Should().Be("Pump manual");
        metadata.Author.Should().Be("Jo Example");
    }

    [Fact]
    public void Given_Parts_That_Are_No_Xml_They_Are_Passed_By()
    {
        // Arrange
        var document = WordSources.Of(AddPictureAndPage, WordSources.Text("Text"));

        // Act
        var markdown = Parse(document).Markdown;

        // Assert
        markdown.Should().Be("Text\n");
    }

    [Theory]
    [InlineData("mailto:jo@example.test, ann@@example")]
    [InlineData("http://")]
    [InlineData("http://docs example.test:port/")]
    public void Given_A_Link_That_Is_No_Address_Its_Words_Are_Text(string address)
    {
        // Arrange
        var package = new WordPackage
        {
            Document = HostileDocuments.Word(
                $"<w:p><w:hyperlink xmlns:r=\"{WordPackage.RelationshipTypes}\" r:id=\"r1\"><w:r>"
                + "<w:t>Hello pump world</w:t></w:r></w:hyperlink></w:p>"),
            Relationships = $"<Relationship Id=\"r1\" Type=\"{WordPackage.RelationshipTypes}/hyperlink\" "
                + $"Target=\"{address}\" TargetMode=\"External\"/>"
        };

        // Act
        var markdown = Parse(package.Build()).Markdown;

        // Assert
        markdown.Should().Be("Hello pump world\n");
    }

    [Theory]
    [InlineData("<dcterms:created xsi:type=\"dcterms:W3CDTF\"></dcterms:created>")]
    [InlineData("<dc:title xml:lang=\"de\">Pumpe</dc:title>")]
    [InlineData("<dc:title>Pumpe</dc:title><dc:title>Motor</dc:title>")]
    [InlineData("<dc:unknown>Pumpe</dc:unknown>")]
    public void Given_Properties_That_Word_Would_Not_Write_The_Text_Is_Read(string properties)
    {
        // Arrange
        var package = new WordPackage
        {
            Document = HostileDocuments.Word("<w:p><w:r><w:t>Hello pump world</w:t></w:r></w:p>"),
            Properties = properties
        };

        // Act
        var markdown = Parse(package.Build()).Markdown;

        // Assert
        markdown.Should().Be("Hello pump world\n");
    }

    [Fact]
    public void Given_Items_That_Leave_Out_A_Level_Those_Of_One_Level_Stand_Beside_Each_Other()
    {
        // Arrange
        var document = WordSources.Of(
            WordSources.Item(WordSources.Bullets, 2, "first"),
            WordSources.Item(WordSources.Bullets, 2, "second"),
            WordSources.Item(WordSources.Bullets, 0, "outer"),
            WordSources.Item(WordSources.Bullets, 2, "third"),
            WordSources.Item(WordSources.Bullets, 2, "fourth"));

        // Act
        var html = Parse(document).Html.ReplaceLineEndings("");

        // Assert
        html.Should().Be(
            "<ul><li>first</li><li>second</li></ul><ul><li>outer<ul><li>third</li><li>fourth</li></ul></li></ul>");
    }

    [Theory]
    [InlineData(
        "<w:r><w:t xml:space=\"preserve\">In </w:t></w:r><w:smartTag w:element=\"place\"><w:smartTagPr/>"
        + "<w:smartTag w:element=\"City\"><w:r><w:rPr><w:b/></w:rPr><w:t>Vienna</w:t></w:r></w:smartTag></w:smartTag>",
        "In **Vienna**\n")]
    [InlineData(
        "<w:r><w:ruby><w:rt><w:r><w:t>とうきょう</w:t></w:r></w:rt><w:rubyBase><w:r><w:t>東京</w:t></w:r></w:rubyBase></w:ruby>"
        + "</w:r><w:r><w:t>へ</w:t></w:r>",
        "東京へ\n")]
    public void Given_Words_Within_A_Smart_Tag_Or_Below_Their_Reading_They_Are_Kept(string inline, string expected)
    {
        // Arrange
        var package = new WordPackage
        {
            Document = HostileDocuments.Word($"<w:p>{inline}</w:p>")
        };

        // Act
        var markdown = Parse(package.Build()).Markdown;

        // Assert
        markdown.Should().Be(expected);
    }

    [Fact]
    public void Given_A_Paragraph_Of_200000_Pieces_It_Is_Read()
    {
        // Arrange
        var pieces = string.Concat(Enumerable.Repeat("<w:r><w:t>ten signs.</w:t></w:r>", 200_000));
        var package = new WordPackage
        {
            Document = HostileDocuments.Word($"<w:p>{pieces}</w:p>")
        };
        var body = package.Build();

        // Act
        var document = ThreadWork.Within(Timeouts.Tracked, () => Parse(body));

        // Assert
        document.Html.Should().HaveLength("<p></p>\n".Length + 2_000_000);
    }

    private static void AddPictureAndPage(MainDocumentPart main)
    {
        using var picture = new MemoryStream([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]);
        using var page = new MemoryStream("<!doctype html><p>One<br><p>Two"u8.ToArray());

        main.AddImagePart(ImagePartType.Png).FeedData(picture);
        main.AddAlternativeFormatImportPart(AlternativeFormatImportPartType.Html).FeedData(page);
    }

    private static void AddNoteAndHead(MainDocumentPart main)
    {
        var note = new Footnote(WordSources.Text("With the valve."))
        {
            Id = 7
        };

        main.AddNewPart<FootnotesPart>().Footnotes = new Footnotes(note);
        main.AddNewPart<HeaderPart>().Header = new Header(WordSources.Text("Third edition"));
    }

    private static Run Mark(FieldCharValues type) => new(new FieldChar { FieldCharType = type });

    private static ParsedDocument Parse(byte[] body) => WordParser.Parse(new MemoryStream(body));
}
