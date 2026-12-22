using Flint.Features.Content.MainContent;

namespace Flint.Tests.Features.Content.MainContent;

public class MainContentRuleTests : UnitTestBase
{
    [Theory]
    [InlineData(99, 100, true)]
    [InlineData(100, 500, false)]
    [InlineData(20, 99, false)]
    public void Given_A_Nearly_Empty_Stripped_Body_The_Body_Is_Taken(int stripped, int body, bool taken)
    {
        // Act
        var takes = MainContentRule.TakesBody(stripped, body);

        // Assert
        takes.Should().Be(taken);
    }

    [Theory]
    [InlineData(500, 1000, 800, true)]
    [InlineData(499, 1000, 1000, false)]
    [InlineData(500, 1000, 799, false)]
    [InlineData(0, 0, 0, false)]
    public void Given_A_Marked_Part_It_Is_Taken_With_Its_Text_And_Little_Prose_Beside_It(
        int text, int pageText, int prose, bool taken)
    {
        // Arrange
        var page = new MarkedPart([], pageText, Prose: 1000);
        var marked = new MarkedPart([], text, prose);

        // Act
        var takes = MainContentRule.Takes(marked, page, MainContentRule.Main);

        // Assert
        takes.Should().Be(taken);
    }

    [Fact]
    public void Given_A_Sentence_Beside_A_Short_Page_It_Counts_For_Little()
    {
        // Arrange
        var page = new MarkedPart([], Text: 400, Prose: 300);
        var marked = new MarkedPart([], Text: 300, Prose: 200);

        // Act
        var takes = MainContentRule.Takes(marked, page, MainContentRule.Articles);

        // Assert
        takes.Should().BeTrue();
    }
}
