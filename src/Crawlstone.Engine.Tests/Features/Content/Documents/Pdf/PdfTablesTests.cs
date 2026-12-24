using Crawlstone.Engine.Features.Content.Documents;
using Crawlstone.Engine.Features.Content.Documents.Pdf;
using Crawlstone.Engine.Tests.Features.Content.Documents.Support;

namespace Crawlstone.Engine.Tests.Features.Content.Documents.Pdf;

public class PdfTablesTests : UnitTestBase
{
    [Fact]
    public void Given_Words_Beside_The_Cells_They_Stay_In_The_Text()
    {
        // Arrange
        var pdf = new PdfSources()
            .Box(372, 100, 422, 120).Box(422, 100, 522, 120)
            .Box(372, 120, 422, 140).Box(422, 120, 522, 140)
            .Box(422, 140, 522, 160)
            .Line("The price of the motor", 114, 78).Line("1a", 114, 378).Line("120", 114, 428)
            .Line("The price of the wheel", 134, 78).Line("1b", 134, 378).Line("35", 134, 428)
            .Line("Both of them and the box they come in", 154, 78).Line("sum", 154, 378).Line("155", 154, 428);

        // Act
        var document = Parse(pdf);

        // Assert
        document.Words.Should().BeEquivalentTo(pdf.Words);
        document.Markdown.Should().Contain("| 1a | 120 |");
        document.Markdown.Should().Contain("Both of them and the box they come in sum");
    }

    [Fact]
    public void Given_A_Cell_That_Goes_On_Below_The_Next_Row_Keeps_Its_Columns()
    {
        // Arrange
        var pdf = new PdfSources()
            .Box(72, 100, 172, 120).Box(172, 100, 272, 120).Box(272, 100, 372, 120)
            .Box(72, 120, 172, 160).Box(172, 120, 272, 140).Box(272, 120, 372, 140)
            .Box(172, 140, 272, 160).Box(272, 140, 372, 160)
            .Line("Part", 114, 78).Line("Size", 114, 178).Line("Price", 114, 278)
            .Line("Motor", 134, 78).Line("small", 134, 178).Line("120", 134, 278)
            .Line("large", 154, 178).Line("180", 154, 278);

        // Act
        var document = Parse(pdf);

        // Assert
        document.Markdown.Should().Be(
            """
            | Part | Size | Price |
            | --- | --- | --- |
            | Motor | small | 120 |
            |  | large | 180 |

            """);
    }

    [Fact]
    public void Given_Boxes_Within_Boxes_They_Are_A_Drawing_Whose_Words_Come_Once()
    {
        // Arrange
        var pdf = new PdfSources()
            .Box(72, 100, 372, 260)
            .Box(90, 130, 170, 150).Box(230, 130, 310, 150)
            .Box(130, 180, 250, 200)
            .Line("Pump", 114, 78)
            .Line("Motor", 144, 96).Line("Wheel", 144, 236)
            .Line("Housing", 194, 136);

        // Act
        var document = Parse(pdf);

        // Assert
        document.Html.Should().NotContain("<table>");
        document.Words.Should().BeEquivalentTo(pdf.Words);
    }

    [Fact]
    public void Given_Figures_In_Rows_Without_Rules_Between_Or_Beside_Them_Each_Row_Stands_For_Itself()
    {
        // Arrange
        var pdf = new PdfSources()
            .Rule(100, 72, 472).Rule(120, 72, 472).Rule(160, 72, 472).Rule(200, 72, 472)
            .Stroke(172, 100, 200).Stroke(272, 100, 200).Stroke(372, 100, 200)
            .Line("Part", 114, 78).Line("small", 114, 178).Line("large", 114, 278).Line("both", 114, 378)
            .Line("Motor", 134, 78).Line("120", 134, 178).Line("180", 134, 278).Line("$300", 134, 378)
            .Line("Wheel", 152, 78).Line("35", 152, 178).Line("45", 152, 278).Line("80", 152, 378)
            .Line("Valve", 174, 78).Line("7", 174, 178).Line("8", 174, 278).Line("15", 174, 378)
            .Line("Box", 192, 78).Line("1", 192, 178).Line("2", 192, 278).Line("3", 192, 378);

        // Act
        var document = Parse(pdf);

        // Assert
        document.Markdown.Should().Be(
            """
            | Part | small | large | both |
            | --- | --- | --- | --- |
            | Motor | 120 | 180 | $300 |
            | Wheel | 35 | 45 | 80 |
            | Valve | 7 | 8 | 15 |
            | Box | 1 | 2 | 3 |

            """);
    }

    [Fact]
    public void Given_Text_On_More_Than_One_Line_In_Each_Cell_The_Row_Stays_One()
    {
        // Arrange
        var pdf = new PdfSources()
            .Box(72, 100, 222, 120).Box(222, 100, 372, 120)
            .Box(72, 120, 222, 160).Box(222, 120, 372, 160)
            .Line("Part", 114, 78).Line("Use", 114, 228)
            .Line("The motor of", 134, 78).Line("turns the wheel", 134, 228)
            .Line("the pump", 152, 78).Line("on the roof", 152, 228);

        // Act
        var document = Parse(pdf);

        // Assert
        document.Markdown.Should().Contain("| The motor of the pump | turns the wheel on the roof |");
    }

    [Fact]
    public void Given_Sums_Under_The_Right_Of_An_Invoice_They_Are_Rows_Of_Its_Table()
    {
        // Arrange
        var pdf = new PdfSources();
        string[] left = ["Item", "Motor", "Wheel", "", "", ""];
        string[] middle = ["Pieces", "1", "2", "Sum", "Tax", "Total"];
        string[] right = ["Price", "120", "35", "155", "31", "186"];

        for (var row = 0; row < left.Length; row++)
        {
            var top = 100 + 20 * row;
            pdf.Box(312, top, 392, top + 20).Box(392, top, 472, top + 20)
                .Line(middle[row], top + 14, 318).Line(right[row], top + 14, 398);
            if (left[row].Length > 0) pdf.Box(72, top, 312, top + 20).Line(left[row], top + 14, 78);
        }

        // Act
        var document = Parse(pdf);

        // Assert
        document.Words.Should().BeEquivalentTo(pdf.Words);
        document.Markdown.Should().Contain("| Wheel | 2 | 35 |");
        document.Markdown.Should().Contain("|  | Total | 186 |");
    }

    [Fact]
    public void Given_Boxes_To_Fill_In_At_The_End_Of_Lines_The_Lines_Stay_Whole()
    {
        // Arrange
        var pdf = new PdfSources()
            .Box(322, 100, 402, 120).Box(402, 100, 482, 120)
            .Box(322, 120, 402, 140).Box(402, 120, 482, 140)
            .Box(402, 140, 482, 160).Box(402, 160, 482, 180)
            .Line("The children of your own", 114, 78).Line("3a", 114, 328).Line("$", 114, 408)
            .Line("The others who live there", 134, 78).Line("3b", 134, 328).Line("$", 134, 408)
            .Line("What you earn from other work and expect to earn again next year", 154, 78).Line("4a", 154, 408)
            .Line("What you may take off", 174, 78).Line("4b", 174, 408);

        // Act
        var document = Parse(pdf);

        // Assert
        document.Words.Should().BeEquivalentTo(pdf.Words);
        document.Html.Should().NotContain("<table>");
        document.Markdown.Should().Contain("What you earn from other work and expect to earn again next year 4a");
    }

    [Theory]
    [InlineData("continuing operations", "80")]
    [InlineData("Other revenue", "(3%)")]
    public void Given_A_Name_Or_A_Figure_On_Two_Lines_Their_Row_Stays_One(string name, string figure)
    {
        // Arrange
        var pdf = new PdfSources()
            .Box(72, 100, 272, 120).Box(272, 100, 372, 120).Box(372, 100, 472, 120)
            .Box(72, 120, 272, 160).Box(272, 120, 372, 160).Box(372, 120, 472, 160)
            .Line("Year", 114, 78).Line("2025", 114, 278).Line("2026", 114, 378)
            .Line("Revenue from", 134, 78).Line("1,200", 134, 278).Line("1,300", 134, 378)
            .Line(name, 152, 78).Line(figure, 152, 278).Line(figure, 152, 378);

        // Act
        var document = Parse(pdf);

        // Assert
        document.Markdown.Should().Contain($"| Revenue from {name} | 1,200 {figure} | 1,300 {figure} |");
    }

    [Fact]
    public void Given_Losses_In_Brackets_The_Rows_Still_Stand_For_Themselves()
    {
        // Arrange
        var pdf = new PdfSources()
            .Box(72, 100, 272, 120).Box(272, 100, 372, 120).Box(372, 100, 472, 120)
            .Box(72, 120, 272, 160).Box(272, 120, 372, 160).Box(372, 120, 472, 160)
            .Line("Year", 114, 78).Line("2025", 114, 278).Line("2026", 114, 378)
            .Line("Revenue", 134, 78).Line("1,200", 134, 278).Line("1,300", 134, 378)
            .Line("Cost of sales", 152, 78).Line("(800)", 152, 278).Line("(750)", 152, 378);

        // Act
        var document = Parse(pdf);

        // Assert
        document.Markdown.Should().Contain("| Revenue | 1,200 | 1,300 |\n| Cost of sales | (800) | (750) |");
    }

    private static ParsedDocument Parse(PdfSources pdf) => PdfParser.Parse(pdf.Build(), int.MaxValue);
}
