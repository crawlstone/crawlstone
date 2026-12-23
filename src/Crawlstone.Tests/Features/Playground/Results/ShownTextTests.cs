using Crawlstone.Features.Playground.Results;

namespace Crawlstone.Tests.Features.Playground.Results;

public class ShownTextTests : UnitTestBase
{
    [Fact]
    public void Given_A_Short_Text_It_Is_Shown_Whole()
    {
        // Arrange
        var text = new string('a', ShownText.MaxLength);

        // Act & Assert
        ShownText.IsCut(text).Should().BeFalse();
        ShownText.Of(text).Should().BeSameAs(text);
    }

    [Fact]
    public void Given_A_Long_Text_It_Ends_With_A_Line()
    {
        // Arrange
        var line = new string('a', 99) + "\n";
        var text = string.Concat(Enumerable.Repeat(line, 10_000));

        // Act
        var shown = ShownText.Of(text);

        // Assert
        shown.Should().EndWith("a");
        shown.Length.Should().Be(ShownText.MaxLength - 1);
    }

    [Fact]
    public void Given_No_Line_Near_The_End_No_Character_Is_Cut_In_Half()
    {
        // Arrange
        var text = "a" + string.Concat(Enumerable.Repeat("😀", ShownText.MaxLength));

        // Act
        var shown = ShownText.Of(text);

        // Assert
        char.IsHighSurrogate(shown[^1]).Should().BeFalse();
        shown.Length.Should().Be(ShownText.MaxLength - 1);
    }
}
