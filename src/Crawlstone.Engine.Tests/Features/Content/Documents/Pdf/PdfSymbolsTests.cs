using Crawlstone.Engine.Features.Content.Documents.Pdf;
using Crawlstone.Engine.Tests.Features.Content.Documents.Support;

namespace Crawlstone.Engine.Tests.Features.Content.Documents.Pdf;

public class PdfSymbolsTests : UnitTestBase
{
    [Theory]
    [InlineData("Symbol", "a", "α")]
    [InlineData("ZapfDingbats", "4", "✔")]
    [InlineData("ABCDEF+ZapfDingbats", "4", "✔")]
    [InlineData("ABCDEF+Wingdings-Regular", "\u00fc", "✔")]
    [InlineData("ABCDEF+Wingdings-Regular", "w", "◆")]
    [InlineData("Wingdings2", "P", "✓")]
    public void Given_A_Font_Of_Symbols_They_Are_Written_As_Unicode_Has_Them(string font, string code, string expected)
    {
        // Arrange
        var pdf = RawPdf.WithFont(FontOf(font), Shown(code), DescriptorOf(font));

        // Act
        var document = PdfParser.Parse(pdf, int.MaxValue);

        // Assert
        document.Words.Should().Equal(expected);
    }

    [Theory]
    [InlineData("Symbol", "F061", "α")]
    [InlineData("Wingdings", "F0E0", "→")]
    [InlineData("OpenSymbol", "E085", ">")]
    [InlineData("Wingdings", "F0A2", "\uf0a2")]
    [InlineData("Arial", "F061", "\uf061")]
    public void Given_Places_Of_The_Fonts_Own_A_Known_One_Is_Written_And_No_Other_Lost(
        string font, string code, string expected)
    {
        // Arrange
        var map = $"""
            begincmap
            1 begincodespacerange
            <00> <ff>
            endcodespacerange
            1 beginbfchar
            <61> <{code}>
            endbfchar
            endcmap
            """;
        var pdf = RawPdf.WithFont(
            FontOf(font, "/ToUnicode 7 0 R"), Shown("a"), DescriptorOf(font), RawPdf.Stream(map));

        // Act
        var document = PdfParser.Parse(pdf, int.MaxValue);

        // Assert
        document.Words.Should().Equal(expected);
    }

    private static string FontOf(string name, string more = "")
    {
        var widths = string.Join(' ', Enumerable.Repeat("600", 256));

        return $"<< /Type /Font /Subtype /TrueType /BaseFont /{name} /FirstChar 0 /LastChar 255 /Widths [{widths}]"
            + $" /FontDescriptor 6 0 R {more} >>";
    }

    private static string DescriptorOf(string name) =>
        $"<< /Type /FontDescriptor /FontName /{name} /Flags 4 /FontBBox [0 0 600 700] /ItalicAngle 0"
        + " /Ascent 700 /Descent 0 /CapHeight 700 /StemV 80 >>";

    private static string Shown(string text) => $"BT /F1 12 Tf 72 700 Td ({text}) Tj ET";
}
