using Crawlstone.Components.Words;

namespace Crawlstone.Tests.Components.Words;

public class JsonLinesTests : UnitTestBase
{
    [Theory]
    [InlineData("""{"q":"Gr\u00F6\u00DFe"}""", """  "q": "Größe" """)]
    [InlineData("""{"q":"\uD83D\uDE00 & <b>"}""", """  "q": "😀 & <b>" """)]
    [InlineData("""{"q":"C:\\uD83D\\uDE00"}""", """  "q": "C:\\uD83D\\uDE00" """)]
    public void Given_Json_It_Reads_As_Lines_With_Its_Own_Letters(string json, string line)
    {
        // Act
        var lines = JsonLines.Of(json).ReplaceLineEndings("\n").Split('\n');

        // Assert
        lines.Should().Equal("{", line.TrimEnd(), "}");
    }

    [Fact]
    public void Given_A_Text_That_Was_Cut_It_Stays_As_It_Is()
    {
        // Act
        var lines = JsonLines.Of("""{"q":"cut of…""");

        // Assert
        lines.Should().Be("""{"q":"cut of…""");
    }
}
