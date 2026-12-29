using System.Text;
using Crawlstone.Engine.Content.Documents.Pdf;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Content.Documents.Support;

namespace Crawlstone.Engine.Tests.Content.Documents.Pdf;

public class PdfParserTests : UnitTestBase
{
    [Theory]
    [MemberData(nameof(Packings))]
    public void Given_A_Page_However_Packed_It_Is_Read(string filters, Func<string, byte[]> packed, string parameters)
    {
        // Arrange
        var page = RawPdf.Stream(packed(RawPdf.Text), filters, $"/DecodeParms [{parameters}]");

        // Act
        var document = PdfParser.Parse(RawPdf.OnePageOf(page), int.MaxValue);

        // Assert
        document.Markdown.Should().Be("Hello pump world\n");
    }

    public static TheoryData<string, Func<string, byte[]>, string> Packings() =>
        new()
        {
            { "/LZWDecode", text => PdfPackings.Lzw(text), "" },
            { "/RunLengthDecode", text => PdfPackings.RunLength(text), "" },
            { "/FlateDecode /LZWDecode", text => PdfPackings.Flate(PdfPackings.Lzw(text)), "" },
            {
                "/FlateDecode",
                text => PdfPackings.Flate(Encoding.Latin1.GetBytes($"\0{text}")),
                $"<< /Predictor 10 /Columns {RawPdf.Text.Length} >>"
            }
        };

    [Fact]
    public void Given_Larger_Text_It_Becomes_Headings_By_Its_Size()
    {
        // Arrange
        var pdf = new PdfSources()
            .Line("Pump manual", 80, size: 22)
            .Lines(120, PdfSources.Left, "The pump moves water from the well into the tank on the roof.")
            .Line("Before you start", 160, size: 16)
            .Lines(190, PdfSources.Left, "Close the valve and read the whole of this page with care.")
            .Bold("Tools", 220)
            .Lines(240, PdfSources.Left, "You need a wrench and a bucket, which come in the box.");

        // Act
        var markdown = MarkdownOf(pdf);

        // Assert
        markdown.Should().Be(
            """
            # Pump manual

            The pump moves water from the well into the tank on the roof.

            ## Before you start

            Close the valve and read the whole of this page with care.

            ### Tools

            You need a wrench and a bucket, which come in the box.

            """);
    }

    [Fact]
    public void Given_Lines_Of_A_Paragraph_They_Are_Joined_And_A_Gap_Starts_The_Next()
    {
        // Arrange
        var pdf = new PdfSources()
            .Lines(
                100,
                PdfSources.Left,
                "The first line of the paragraph runs to the margin of the page",
                "and goes on in the second line to the margin of the same page",
                "until it ends.")
            .Lines(160, PdfSources.Left, "The next one starts after a gap in the text of this same page.");

        // Act
        var markdown = MarkdownOf(pdf);

        // Assert
        markdown.Should().Be(
            """
            The first line of the paragraph runs to the margin of the page and goes on in the second line to the margin of the same page until it ends.

            The next one starts after a gap in the text of this same page.

            """);
    }

    [Theory]
    [InlineData("The installa-", "tion of it takes a day or two", "The installation of it takes a day or two\n")]
    [InlineData("A self-made plan is a self-", "made plan and nothing more", "A self-made plan is a self-made plan and nothing more\n")]
    [InlineData("The well-known data is well-", "formed", "The well-known data is well-formed\n")]
    [InlineData("A well-known log-in and an in-", "stallation", "A well-known log-in and an installation\n")]
    [InlineData("The non-stop pump is non-appli-", "cable", "The non-stop pump is non-applicable\n")]
    [InlineData("They read it to end and test it end-to-", "end", "They read it to end and test it end-to-end\n")]
    [InlineData("They stand under it to under-", "stand", "They stand under it to understand\n")]
    [InlineData("Eine Steuer, die zahlung der Steuer-", "zahlung", "Eine Steuer, die zahlung der Steuerzahlung\n")]
    [InlineData("See example.test/uri-", "schemes for it", "See example.test/uri-schemes for it\n")]
    [InlineData("All of the pages 10-", "20 are about the pump", "All of the pages 10-20 are about the pump\n")]
    public void Given_A_Hyphen_At_The_End_Of_A_Line_It_Goes_Unless_It_Is_The_Words_Own(
        string first, string second, string expected)
    {
        // Arrange
        var pdf = new PdfSources().Lines(100, PdfSources.Left, first, second);

        // Act
        var markdown = MarkdownOf(pdf);

        // Assert
        markdown.Should().Be(expected);
    }

    [Fact]
    public void Given_Two_Columns_The_Left_One_Is_Read_First()
    {
        // Arrange
        var pdf = new PdfSources()
            .Line("A title above both of the columns", 80, size: 20)
            .Lines(120, 72, Column("left", 8))
            .Lines(120, 310, Column("right", 8));

        // Act
        var markdown = MarkdownOf(pdf);

        // Assert
        markdown.Should().StartWith("# A title above both of the columns\n\nThe left column has line number 1");
        markdown.IndexOf("left column has line number 8").Should().BeLessThan(markdown.IndexOf("right column has line"));
    }

    [Fact]
    public void Given_Bullets_And_Numbers_They_Become_Lists_Within_Each_Other()
    {
        // Arrange
        var pdf = new PdfSources()
            .Line("The parts are named in the list below it.", 100)
            .Line("3. A motor that turns", 125)
            .Line("4. A wheel that is turned", 140)
            .Line("• by the motor, or by a hand that takes the", 155, 90)
            .Line("place of it", 168, 99)
            .Line("• by the water", 183, 90)
            .Line("5. A pipe", 198);

        // Act
        var markdown = MarkdownOf(pdf);

        // Assert
        markdown.Should().Be(
            """
            The parts are named in the list below it.

            3. A motor that turns
            4. A wheel that is turned
               - by the motor, or by a hand that takes the place of it
               - by the water
            5. A pipe

            """);
    }

    [Fact]
    public void Given_A_Round_Letter_Of_A_Typewriter_As_Bullet_It_Starts_An_Item_Within_The_One_Before()
    {
        // Arrange
        var pdf = new PdfSources()
            .Line("• The motor turns the wheel", 100)
            .Code("o", 115, 90).Line("by day", 115, 108)
            .Code("o", 130, 90).Line("by night", 130, 108)
            .Line("• The wheel moves the water", 145);

        // Act
        var markdown = MarkdownOf(pdf);

        // Assert
        markdown.Should().Be(
            """
            - The motor turns the wheel
              - by day
              - by night
            - The wheel moves the water

            """);
    }

    [Fact]
    public void Given_Rules_Around_Cells_They_Become_A_Table_Between_The_Text()
    {
        // Arrange
        var pdf = new PdfSources()
            .Line("What each of the parts of the pump costs is told here.", 80)
            .Rule(100, 72, 372).Rule(120, 72, 372).Rule(140, 72, 372).Rule(160, 72, 372)
            .Stroke(72, 100, 160).Stroke(222, 100, 160).Stroke(372, 100, 160)
            .Line("Part", 114, 78).Line("Price", 114, 228)
            .Line("Motor", 134, 78).Line("120", 134, 228)
            .Line("Wheel", 154, 78).Line("35", 154, 228)
            .Line("All of the prices are without the tax of your country.", 185);

        // Act
        var markdown = MarkdownOf(pdf);

        // Assert
        markdown.Should().Be(
            """
            What each of the parts of the pump costs is told here.

            | Part | Price |
            | --- | --- |
            | Motor | 120 |
            | Wheel | 35 |

            All of the prices are without the tax of your country.

            """);
    }

    [Fact]
    public void Given_A_Frame_Around_Text_It_Is_No_Table()
    {
        // Arrange
        var pdf = new PdfSources()
            .Rule(80, 60, 500).Rule(130, 60, 500).Stroke(60, 80, 130).Stroke(500, 80, 130)
            .Line("Never open the pump while it runs, water comes out.", 105);

        // Act
        var markdown = MarkdownOf(pdf);

        // Assert
        markdown.Should().Be("Never open the pump while it runs, water comes out.\n");
    }

    [Fact]
    public void Given_Running_Heads_And_Page_Numbers_They_Are_Left_Out()
    {
        // Arrange
        var pdf = new PdfSources();

        for (var page = 1; page <= 4; page++)
        {
            if (page > 1) pdf.Page();
            pdf
                .Line("Pump manual, third edition", 40)
                .Line($"The page about the part {page} has this one line and no other.", 300)
                .Line($"Page {page} of 4", 810, 280);
        }

        // Act
        var markdown = MarkdownOf(pdf);

        // Assert
        markdown.Should().NotContain("of 4");
        markdown.Should().NotContain("edition");
        markdown.Should().Contain("The page about the part 4 has this one line and no other.");
    }

    [Fact]
    public void Given_The_Title_Of_A_Chapter_On_Each_Of_Its_Pages_Only_The_First_Stays()
    {
        // Arrange
        string[] parts = ["motor", "wheel", "tank"];
        var pdf = new PdfSources();

        for (var page = 1; page <= 12; page++)
        {
            if (page > 1) pdf.Page();
            pdf
                .Line($"About the {parts[(page - 1) / 4]}", 40)
                .Line($"The page about the part {page} has this one line and no other.", 300);
        }

        // Act
        var markdown = MarkdownOf(pdf);

        // Assert
        markdown.Split("About the motor").Should().HaveCount(2);
        markdown.Split("About the wheel").Should().HaveCount(2);
    }

    [Fact]
    public void Given_Entries_Whose_Further_Lines_Stand_In_Each_Is_A_Paragraph()
    {
        // Arrange
        var pdf = new PdfSources()
            .Line("Motor: the part that turns the wheel and that needs power from", 100)
            .Line("the grid or from a battery which stands beside it in the box", 113, 100)
            .Line("and is loaded there", 126, 100)
            .Line("Wheel: the part that is turned by the motor and that moves the", 139)
            .Line("water from the well up to the tank which stands on the roof", 152, 100)
            .Line("and that needs oil", 165, 100)
            .Line("Tank: the last part", 178);

        // Act
        var markdown = MarkdownOf(pdf);

        // Assert
        markdown.Should().MatchRegex("^Motor: .* is loaded there\n\nWheel: .* needs oil\n\nTank: the last part\n$");
    }

    [Fact]
    public void Given_Pages_That_Are_All_Alike_Their_Text_Stays()
    {
        // Act
        var markdown = PdfParser.Parse(RawPdf.ManyPages(3), 10).Markdown;

        // Assert
        markdown.Should().Be("Hello pump world\n\nHello pump world\n\nHello pump world\n");
    }

    [Fact]
    public void Given_A_Sentence_That_Goes_On_On_The_Next_Page_It_Is_One_Paragraph()
    {
        // Arrange
        var pdf = new PdfSources()
            .Lines(400, PdfSources.Left, "This sentence starts on the first page")
            .Page()
            .Lines(100, PdfSources.Left, "and ends on the second.");

        // Act
        var markdown = MarkdownOf(pdf);

        // Assert
        markdown.Should().Be("This sentence starts on the first page and ends on the second.\n");
    }

    [Fact]
    public void Given_A_Typewriter_Font_The_Lines_Become_Code_With_Their_Indent()
    {
        // Arrange
        var pdf = new PdfSources()
            .Line("Set the speed of the pump in its settings file, as shown.", 100)
            .Code("pump:", 130)
            .Code("speed: 3", 143, PdfSources.Left + 2 * 0.6 * PdfSources.Body);

        // Act
        var markdown = MarkdownOf(pdf);

        // Assert
        markdown.Should().EndWith("```\npump:\n  speed: 3\n```\n");
    }

    [Fact]
    public void Given_A_Link_Its_Words_Carry_The_Address()
    {
        // Arrange
        var pdf = new PdfSources()
            .Line("Read", 100)
            .Line("the guide", 100, 105)
            .Link("https://docs.example.test/guide", 100, 104, 155);

        // Act
        var content = PdfParser.Parse(pdf.Build(), 10).ToContent();

        // Assert
        content.Markdown.Should().Be("Read [the guide](https://docs.example.test/guide)\n");
        content.Links.Should().ContainSingle(link => link.Url == "https://docs.example.test/guide");
    }

    [Fact]
    public void Given_A_Link_Without_A_Place_The_Text_Of_Its_Page_Is_Read()
    {
        // Arrange
        const string Link = "<< /Type /Annot /Subtype /Link /A << /S /URI /URI (https://a.test/) >> >>";

        // Act
        var markdown = PdfParser.Parse(RawPdf.WithAnnotation(Link), 10).ToContent().Markdown;

        // Assert
        markdown.Should().Be("Hello pump world\n");
    }

    [Fact]
    public void Given_Ligatures_They_Are_Written_As_Letters()
    {
        // Arrange
        const string font =
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica"
            + " /Encoding << /Type /Encoding /Differences [1 /fi /fl] >> >>";
        var pdf = RawPdf.WithFont(font, "BT /F1 12 Tf 72 700 Td (A \\001lter for the \\002ow) Tj ET");

        // Act
        var markdown = PdfParser.Parse(pdf, 10).Markdown;

        // Assert
        markdown.Should().Be("A filter for the flow\n");
    }

    [Theory]
    [InlineData("0 1 -1 0 300 100")]
    [InlineData("0 -1 1 0 300 700")]
    [InlineData("-1 0 0 -1 500 300")]
    public void Given_A_Page_Whose_Text_Is_Turned_It_Is_Read_All_The_Same(string matrix)
    {
        // Arrange
        var pdf = RawPdf.OnePage(
            $"BT /F1 12 Tf 14 TL {matrix} Tm (Hello pump world, this line is the first) Tj"
            + " T* (and this one is the last) Tj ET");

        // Act
        var markdown = PdfParser.Parse(pdf, 10).Markdown;

        // Assert
        markdown.Should().Be("Hello pump world, this line is the first and this one is the last\n");
    }

    [Fact]
    public void Given_Pages_Without_Text_Or_Images_A_Warning_Says_So()
    {
        // Act
        var parsed = PdfParser.Parse(RawPdf.OnePage("0 0 m 9 9 l S"), 10);

        // Assert
        parsed.Html.Should().BeEmpty();
        parsed.Warnings.Should().Equal("The PDF holds no text.");
    }

    [Fact]
    public void Given_Only_Images_The_Answer_Says_So()
    {
        // Arrange
        var pdf = new PdfSources()
            .Image()
            .Page()
            .Image()
            .Build();

        // Act
        var thrown = Record.Exception(() => PdfParser.Parse(pdf, 10));

        // Assert
        thrown.Should().BeOfType<CrawlstoneException>();
        ((CrawlstoneException)thrown!).Error.Code.Should().Be(ErrorCode.Unprocessable);
        thrown.Message.Should().Be("The PDF holds only scanned images.");
    }

    [Fact]
    public void Given_Some_Scanned_Pages_A_Warning_Counts_Them()
    {
        // Arrange
        var pdf = new PdfSources()
            .Line("The one page with text", 100)
            .Page()
            .Image()
            .Build();

        // Act
        var parsed = PdfParser.Parse(pdf, 10);

        // Assert
        parsed.Warnings.Should().Equal("1 of 2 pages are scanned images without text.");
        parsed.Markdown.Should().Be("The one page with text\n");
    }

    [Fact]
    public void Given_More_Pages_Than_Asked_For_The_Rest_Is_Left_Out_With_A_Warning()
    {
        // Arrange
        var pdf = new PdfSources()
            .Line("First page", 400)
            .Page()
            .Line("Second page", 300)
            .Page()
            .Line("Third page", 200)
            .Build();

        // Act
        var parsed = PdfParser.Parse(pdf, 2);

        // Assert
        parsed.Markdown.Should().Be("First page\n\nSecond page\n");
        parsed.Metadata.PageCount.Should().Be(3);
        parsed.Metadata.PagesRead.Should().Be(2);
        parsed.Warnings.Should().Equal("Only the first 2 of 3 pages were read.");
    }

    [Fact]
    public void Given_Pages_Of_All_Kinds_Every_Word_Comes_Out_Once()
    {
        // Arrange
        var pdf = new PdfSources()
            .Line("A title above both of the columns", 80, size: 20)
            .Lines(120, 72, Column("left", 8)).Lines(120, 310, Column("right", 8))
            .Box(72, 300, 172, 320).Box(172, 300, 272, 320).Box(72, 320, 172, 340).Box(172, 320, 272, 340)
            .Line("Part", 314, 78).Line("Price", 314, 178).Line("beside", 314, 300)
            .Line("Motor", 334, 78).Line("120", 334, 178).Line("it", 334, 300)
            .Box(72, 400, 272, 440).Box(90, 410, 130, 430).Box(180, 410, 220, 430)
            .Line("in", 425, 96).Line("frames", 425, 186).Line("a", 425, 75).Line("figure", 460)
            .Code("pump   --start  now", 500).Code("pump --stop", 513)
            .Page()
            .Bold("Tools", 100)
            .Line("The last page holds one more sentence, and it ends here.", 130);

        // Act
        var document = PdfParser.Parse(pdf.Build(), int.MaxValue);

        // Assert
        document.Words.Should().BeEquivalentTo(pdf.Words.Where(word => word.Length > 0));
    }

    [Fact]
    public void Given_A_Password_The_Answer_Names_It()
    {
        // Act
        var thrown = Record.Exception(() => PdfParser.Parse(RawPdf.Encrypted(), 10));

        // Assert
        thrown.Should().BeOfType<CrawlstoneException>();
        thrown!.Message.Should().Be("The PDF is protected with a password.");
    }

    [Fact]
    public void Given_Information_About_The_Document_It_Becomes_Metadata()
    {
        // Arrange
        var pdf = new PdfSources()
            .Information("Pump manual", "Jo Example")
            .Line("Text", 100)
            .Build();

        // Act
        var metadata = PdfParser.Parse(pdf, 10).Metadata;

        // Assert
        metadata.Title.Should().Be("Pump manual");
        metadata.Author.Should().Be("Jo Example");
        metadata.PageCount.Should().Be(1);
    }

    private static string MarkdownOf(PdfSources pdf) => PdfParser.Parse(pdf.Build(), 500).Markdown;

    private static string[] Column(string name, int lines) =>
    [
        .. Enumerable
            .Range(1, lines)
            .Select(line => $"The {name} column has line number {line}")
    ];
}
