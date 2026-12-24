using Crawlstone.Engine.Features.Content.MainContent;

namespace Crawlstone.Engine.Tests.Features.Content.MainContent;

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
    [InlineData(500, 800, 650, true)]
    [InlineData(499, 1000, 1000, false)]
    [InlineData(500, 799, 1000, false)]
    [InlineData(500, 1000, 649, false)]
    public void Given_A_Marked_Part_It_Is_Taken_With_Its_Text_And_Little_Prose_Beside_It(
        int text, int prose, int unlinked, bool taken)
    {
        // Arrange
        var page = new MarkedPart([], Text: 1000, Prose: 1000, Unlinked: 1000, Headlines: 2);
        var marked = new MarkedPart([], text, prose, unlinked, Headlines: 1);

        // Act
        var takes = MainContentRule.Takes(marked, page, MainContentRule.Main);

        // Assert
        takes.Should().Be(taken);
    }

    [Fact]
    public void Given_A_Sentence_Beside_A_Short_Page_It_Counts_For_Little()
    {
        // Arrange
        var page = new MarkedPart([], Text: 400, Prose: 300, Unlinked: 400, Headlines: 1);
        var marked = new MarkedPart([], Text: 300, Prose: 200, Unlinked: 300, Headlines: 1);

        // Act
        var takes = MainContentRule.Takes(marked, page, MainContentRule.Articles);

        // Assert
        takes.Should().BeTrue();
    }

    [Theory]
    [InlineData(1_000, 12, true)]
    [InlineData(1_000, 11, false)]
    [InlineData(1_650, 11, true)]
    public void Given_Headlines_Beside_It_A_Marked_Front_Page_Is_Not_Taken(int prose, int headlines, bool taken)
    {
        // Arrange
        var page = new MarkedPart([], Text: 3000, Prose: prose, Unlinked: 1000, Headlines: 16);
        var marked = new MarkedPart([], Text: 2000, Prose: prose, Unlinked: 1000, Headlines: headlines);

        // Act
        var takes = MainContentRule.Takes(marked, page, MainContentRule.Main);

        // Assert
        takes.Should().Be(taken);
    }
}
