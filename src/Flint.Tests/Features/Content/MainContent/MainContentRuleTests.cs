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
    [InlineData(500, 1000, true)]
    [InlineData(499, 1000, false)]
    [InlineData(0, 0, false)]
    public void Given_Half_The_Text_The_Marked_Part_Is_Taken(int marked, int stripped, bool taken)
    {
        // Act
        var takes = MainContentRule.TakesMarked(marked, stripped);

        // Assert
        takes.Should().Be(taken);
    }

    [Theory]
    [InlineData(true, 600, 5, 5, 5, true)]
    [InlineData(false, 600, 5, 5, 5, false)]
    [InlineData(true, 599, 5, 5, 5, false)]
    [InlineData(true, 900, 4, 5, 5, true)]
    [InlineData(true, 900, 3, 5, 5, false)]
    [InlineData(true, 900, 5, 3, 5, false)]
    [InlineData(true, 900, 5, 5, 3, false)]
    public void Given_A_Readable_Part_It_Is_Taken_When_It_Keeps_The_Page(
        bool readable, int text, int tables, int codeBlocks, int lists, bool taken)
    {
        // Arrange
        var stripped = new ContentShape(Text: 1000, Tables: 5, CodeBlocks: 5, Lists: 5);
        var candidate = new ContentShape(Text: text, Tables: tables, CodeBlocks: codeBlocks, Lists: lists);

        // Act
        var takes = MainContentRule.TakesReadable(readable, candidate, stripped);

        // Assert
        takes.Should().Be(taken);
    }
}
