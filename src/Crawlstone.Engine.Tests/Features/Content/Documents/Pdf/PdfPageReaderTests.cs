using Crawlstone.Engine.Features.Content.Documents;
using Crawlstone.Engine.Features.Content.Documents.Pdf;
using Crawlstone.Engine.Tests.Features.Content.Documents.Support;

namespace Crawlstone.Engine.Tests.Features.Content.Documents.Pdf;

public class PdfPageReaderTests : UnitTestBase
{
    [Fact]
    public void Given_Turned_Heads_In_A_Ruled_Table_They_Stand_In_Their_Columns()
    {
        // Arrange
        var pdf = RawPdf.OnePage(
            "72 600 100 80 re 172 600 30 80 re 202 600 30 80 re 72 580 100 20 re 172 580 30 20 re 202 580 30 20 re S "
            + Text("1 0 0 1 78 640", "Part")
            + Text("0 1 -1 0 185 606", "Used") + Text("0 1 -1 0 197 606", "often")
            + Text("0 1 -1 0 220 606", "Spare")
            + Text("1 0 0 1 78 586", "Motor") + Text("1 0 0 1 178 586", "yes") + Text("1 0 0 1 208 586", "no"));

        // Act
        var document = Parse(pdf);

        // Assert
        document.Markdown.Should().Be(
            """
            | Part | Used often | Spare |
            | --- | --- | --- |
            | Motor | yes | no |

            """);
    }

    [Fact]
    public void Given_More_Turned_Heads_Than_Cells_Below_Them_The_Table_Stays_Level()
    {
        // Arrange
        var columns = Enumerable.Range(0, 6);
        var rules = columns.Select(column => $"{172 + 30 * column} 600 30 80 re {172 + 30 * column} 580 30 20 re ");
        var heads = columns.Select(column => Text($"0 1 -1 0 {190 + 30 * column} 606", $"Head{column}"));
        var pdf = RawPdf.OnePage(
            "72 600 100 80 re 72 580 100 20 re " + string.Concat(rules) + "S "
            + Text("1 0 0 1 78 640", "Part") + string.Concat(heads)
            + Text("1 0 0 1 78 586", "Motor") + Text("1 0 0 1 178 586", "yes"));

        // Act
        var document = Parse(pdf);

        // Assert
        document.Markdown.Should().Be(
            """
            | Part | Head0 | Head1 | Head2 | Head3 | Head4 | Head5 |
            | --- | --- | --- | --- | --- | --- | --- |
            | Motor | yes |  |  |  |  |  |

            """);
    }

    [Theory]
    [InlineData("0 1 -1 0")]
    [InlineData("0 -1 1 0")]
    [InlineData("-1 0 0 -1")]
    [InlineData("0.866 0.5 -0.5 0.866")]
    public void Given_Text_Turned_Against_The_Page_It_Comes_After_The_Text_Of_The_Page(string turn)
    {
        // Arrange
        var pdf = RawPdf.OnePage(
            Text($"{turn} 300 400", "Turned words about the motor")
            + Text("1 0 0 1 72 100", "The figure shows a pump."));

        // Act
        var document = Parse(pdf);

        // Assert
        document.Markdown.Should().Be("The figure shows a pump.\n\nTurned words about the motor\n");
    }

    [Fact]
    public void Given_More_Names_In_A_Figure_Than_Text_Below_It_The_Text_Is_Read_First()
    {
        // Arrange
        var names = Enumerable
            .Range(1, 8)
            .Select(number => Text($"0 1 -1 0 {100 + 20 * number} 400", $"motor{number}"));
        var pdf = RawPdf.OnePage(string.Concat(names) + Text("1 0 0 1 72 100", "Figure 4: All of the motors"));

        // Act
        var document = Parse(pdf);

        // Assert
        document.Markdown.Should().Be(
            "Figure 4: All of the motors\n\nmotor1 motor2 motor3 motor4 motor5 motor6 motor7 motor8\n");
    }

    [Fact]
    public void Given_A_Comma_Under_The_Letter_Before_It_It_Stands_Without_A_Space()
    {
        // Arrange
        var pdf = RawPdf.OnePage("BT /F1 12 Tf 72 700 Td [(The community) 200 (, and its members)] TJ ET");

        // Act
        var document = Parse(pdf);

        // Assert
        document.Markdown.Should().Be("The community, and its members\n");
    }

    [Theory]
    [InlineData("0 1 -1 0 30 300")]
    [InlineData("0.707 0.707 -0.707 0.707 200 300")]
    public void Given_A_Turned_Stamp_On_Each_Page_A_Sentence_Goes_On_Over_Their_Ends(string stamp)
    {
        // Arrange
        var pdf = RawPdf.Pages(
            Text(stamp, "Draft") + Text("1 0 0 1 72 400", "The motor turns the wheel, and the wheel moves the wa-"),
            Text(stamp, "Draft") + Text("1 0 0 1 72 400", "ter from the well into the tank, from where it runs to"),
            Text(stamp, "Draft") + Text("1 0 0 1 72 400", "the house and the garden."));

        // Act
        var document = Parse(pdf);

        // Assert
        document.Markdown.Should().StartWith(
            "The motor turns the wheel, and the wheel moves the water from the well into the tank, from where it runs"
            + " to the house and the garden.\n");
    }

    [Fact]
    public void Given_A_Turned_Stamp_On_Each_Page_A_List_Goes_On_Over_Their_Ends()
    {
        // Arrange
        var pages = new[] { "one", "two", "three" }
            .Select(item => Text("0.707 0.707 -0.707 0.707 200 300", "Draft") + Text("1 0 0 1 72 400", $"- {item}"));

        // Act
        var document = Parse(RawPdf.Pages([.. pages]));

        // Assert
        document.Markdown.Should().StartWith("- one\n- two\n- three\n");
    }

    [Fact]
    public void Given_A_Turned_Table_Below_Level_Text_It_Keeps_Its_Rows_And_Columns()
    {
        // Arrange
        var pdf = RawPdf.OnePage(
            Text("1 0 0 1 72 100", "The table shows the parts.")
            + "q 0 1 -1 0 500 200 cm 0 40 200 20 re 200 40 100 20 re 0 20 200 20 re 200 20 100 20 re"
            + " 0 0 200 20 re 200 0 100 20 re S "
            + Text("1 0 0 1 6 46", "Name of the part") + Text("1 0 0 1 206 46", "Price")
            + Text("1 0 0 1 6 26", "Motor of the pump") + Text("1 0 0 1 206 26", "120")
            + Text("1 0 0 1 6 6", "Wheel of the pump") + Text("1 0 0 1 206 6", "35") + "Q");

        // Act
        var document = Parse(pdf);

        // Assert
        document.Markdown.Should().Be(
            """
            The table shows the parts.

            | Name of the part | Price |
            | --- | --- |
            | Motor of the pump | 120 |
            | Wheel of the pump | 35 |

            """);
    }

    [Fact]
    public void Given_Turned_Rows_Without_Rules_Each_Is_A_Paragraph()
    {
        // Arrange
        var pdf = RawPdf.OnePage(
            Text("1 0 0 1 72 100", "The table shows the parts.")
            + Text("0 1 -1 0 400 200", "Motor") + Text("0 1 -1 0 400 400", "120")
            + Text("0 1 -1 0 420 200", "Wheel") + Text("0 1 -1 0 420 400", "35")
            + Text("0 1 -1 0 440 200", "Valve") + Text("0 1 -1 0 440 400", "7"));

        // Act
        var document = Parse(pdf);

        // Assert
        document.Markdown.Should().Be("The table shows the parts.\n\nMotor 120\n\nWheel 35\n\nValve 7\n");
    }

    private static string Text(string matrix, string text) => $"BT /F1 12 Tf {matrix} Tm ({text}) Tj ET ";

    private static ParsedDocument Parse(byte[] pdf) => PdfParser.Parse(pdf, int.MaxValue);
}
