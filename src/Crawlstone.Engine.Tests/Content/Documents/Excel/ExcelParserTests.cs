using Crawlstone.Engine.Content.Documents;
using Crawlstone.Engine.Content.Documents.Excel;
using Crawlstone.Engine.Tests.Content.Documents.Support;
using DocumentFormat.OpenXml.Spreadsheet;
using static Crawlstone.Engine.Tests.Content.Documents.Support.ExcelSources;

namespace Crawlstone.Engine.Tests.Content.Documents.Excel;

public class ExcelParserTests : UnitTestBase
{
    [Fact]
    public void Given_Sheets_Each_Is_A_Heading_And_A_Table()
    {
        // Arrange
        var workbook = ExcelSources.Of(
            ("Prices", [Row(Text("Item"), Text("Price")), Row(Shared(0), Number("12.5"))]),
            ("Old", [Row(Text("Item"), Text("Price")), Row(Text("a|b"), Number("7"))]));

        // Act
        var parsed = Parse(workbook);

        // Assert
        parsed.Metadata.Title.Should().Be("Prices");
        parsed.Warnings.Should().BeEmpty();
        parsed.Markdown.Should().Be(
            """
            ## Prices

            | Item | Price |
            | --- | --- |
            | Pump | 12.5 |

            ## Old

            | Item | Price |
            | --- | --- |
            | a\|b | 7 |

            """);
    }

    [Fact]
    public void Given_Empty_Rows_And_Columns_Only_What_Holds_Something_Is_In_The_Table()
    {
        // Arrange
        var rows = new[]
        {
            Row(),
            Row(Text("a", "B2"), Text("b", "XFD2")),
            Row(Text("c", "XFD9"))
        };

        // Act
        var parsed = Parse(ExcelSources.Of(("Far", rows)));

        // Assert
        parsed.Markdown.Should().Contain("| a | b |\n| --- | --- |\n|  | c |");
    }

    [Theory]
    [InlineData("0.30000000000000004", 0, "0.3")]
    [InlineData("1E+15", 0, "1000000000000000")]
    [InlineData("0.125", ExcelSources.Percent, "12.5%")]
    [InlineData("46085", ExcelSources.Date, "2026-03-04")]
    [InlineData("46085.5", ExcelSources.Date, "2026-03-04 12:00:00")]
    [InlineData("0.3125", ExcelSources.Clock, "07:30:00")]
    [InlineData("1.25", ExcelSources.Elapsed, "30:00:00")]
    [InlineData("12.5", ExcelSources.Euro, "12.5")]
    [InlineData("-5", ExcelSources.Date, "-5")]
    [InlineData("9E+99", ExcelSources.Date, "9E+99")]
    [InlineData("1", 99, "1")]
    public void Given_A_Number_Its_Format_Says_How_It_Reads(string stored, uint format, string expected)
    {
        // Act
        var text = TextOf(Number(stored, format));

        // Assert
        text.Should().Be(expected);
    }

    [Fact]
    public void Given_Other_Types_Of_Cells_They_Read_As_In_Excel()
    {
        // Act
        var texts = new[]
        {
            TextOf(Value("1", CellValues.Boolean)),
            TextOf(Value("#DIV/0!", CellValues.Error)),
            TextOf(Value("made by a formula", CellValues.String)),
            TextOf(Shared(0))
        };

        // Assert
        texts.Should().Equal("TRUE", "#DIV/0!", "made by a formula", "Pump");
    }

    [Fact]
    public void Given_A_Workbook_That_Counts_From_1904_The_Dates_Are_Right()
    {
        // Arrange
        var workbook = ExcelSources.Of(countsFrom1904: true, ("A", [Row(Number("44623", ExcelSources.Date))]));

        // Act
        var parsed = Parse(workbook);

        // Assert
        parsed.Html.Should().Contain("<th>2026-03-04</th>");
    }

    [Fact]
    public void Given_More_Cells_Than_A_Page_Can_Hold_The_Rest_Is_Left_Out_With_A_Warning()
    {
        // Arrange
        var wide = Enumerable
            .Range(0, 1_000)
            .Select(_ => Text("x"));
        var rows = Enumerable
            .Range(0, 200)
            .Select(_ => new Row(wide.Select(cell => cell.CloneNode(true))))
            .ToArray();

        // Act
        var parsed = Parse(ExcelSources.Of(("Big", rows)));

        // Assert
        parsed.Words.Count(word => word == "x").Should().Be(ExcelParser.MaxCells);
        parsed.Warnings.Should().ContainSingle(warning => warning.Contains("cells of the workbook"));
    }

    private static string TextOf(Cell cell)
    {
        var html = Parse(ExcelSources.Of(("A", [Row(cell)]))).Html;
        var start = html.IndexOf("<th>", StringComparison.Ordinal) + "<th>".Length;

        return html[start..html.IndexOf("</th>", StringComparison.Ordinal)];
    }

    private static ParsedDocument Parse(byte[] workbook) => ExcelParser.Parse(new MemoryStream(workbook));
}
