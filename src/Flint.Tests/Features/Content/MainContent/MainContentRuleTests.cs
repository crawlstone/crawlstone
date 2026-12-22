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
}
