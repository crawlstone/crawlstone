using Flint.Features.Content.Documents;
using Flint.Features.Content.Documents.Pdf;
using Flint.Tests.Features.Content.Documents.Support;

namespace Flint.Tests.Features.Content.Documents.Pdf;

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

    private static string Text(string matrix, string text) => $"BT /F1 12 Tf {matrix} Tm ({text}) Tj ET ";

    private static ParsedDocument Parse(byte[] pdf) => PdfParser.Parse(pdf, int.MaxValue);
}
