using Crawlstone.Engine.Features.Content.Documents.Pdf;
using PdfRectangle = UglyToad.PdfPig.Core.PdfRectangle;

namespace Crawlstone.Engine.Tests.Features.Content.Documents.Pdf;

public class PdfCodeTests : UnitTestBase
{
    [Fact]
    public void Given_Characters_Set_Further_Apart_Than_They_Are_Wide_The_Spaces_Between_Stay_Single()
    {
        // Arrange
        PdfLine[] lines =
        [
            LineOf(700, "month", "=", "\"Jan\"", "/", "\"Feb\"", "/", "\"Mar\"", "/", "\"Apr\"", ",", "SP", ".", "GMT"),
            LineOf(688, "    day")
        ];

        // Act
        var code = PdfCode.TextOf(lines);

        // Assert
        code.Should().Be("month = \"Jan\" / \"Feb\" / \"Mar\" / \"Apr\" , SP . GMT\n    day");
    }

    // Of characters 5.4 points wide that stand 6 points apart
    private static PdfLine LineOf(double baseline, params string[] texts)
    {
        var words = new List<PdfWord>();
        var column = 0;

        foreach (var text in texts)
        {
            var start = 72 + 6d * (column + text.Length - text.TrimStart().Length);
            column += text.Length + 1;
            words.Add(WordAt(start, baseline, text.Trim()));
        }

        return new PdfLine(words);
    }

    private static PdfWord WordAt(double start, double baseline, string text)
    {
        var end = start + 6 * text.Length - 0.6;

        return new PdfWord(text, new PdfRectangle(start + 1, baseline, end - 1, baseline + 7), baseline, 9)
        {
            Start = start,
            End = end,
            Advance = text.Length == 1 ? 5.4 : 6
        };
    }
}
