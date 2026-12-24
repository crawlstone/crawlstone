using Crawlstone.Ui.Foundations.Buttons;
using Crawlstone.Ui.Foundations.Icons;
using Crawlstone.Ui.Primitives;
using Crawlstone.Ui.Tests.Primitives.Support;

namespace Crawlstone.Ui.Tests.Primitives;

public class EnumExtensionsTests : PrimitivesTestBase
{
    public enum Numbered
    {
        Rotate3d,
        Clock10
    }

    [Fact]
    public void Given_A_One_Word_Name_The_Data_Value_Is_It_In_Lowercase()
    {
        // Act
        var value = ButtonVariant.Outline.DataValue;

        // Assert
        value.Should().Be("outline");
    }

    [Fact]
    public void Given_A_Name_Of_Several_Words_The_Data_Value_Joins_Them_With_Hyphens()
    {
        // Act
        var value = IconName.ArrowDownWideNarrow.DataValue;

        // Assert
        value.Should().Be("arrow-down-wide-narrow");
    }

    [Theory]
    [InlineData(Numbered.Rotate3d, "rotate-3d")]
    [InlineData(Numbered.Clock10, "clock-10")]
    public void Given_A_Number_After_A_Letter_It_Is_A_Word_Of_Its_Own(Numbered name, string expected)
    {
        // Act
        var value = name.DataValue;

        // Assert
        value.Should().Be(expected);
    }
}
