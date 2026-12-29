using Crawlstone.Engine.Content.Metadata;

namespace Crawlstone.Engine.Tests.Content.Metadata;

public class MetadataTextTests : UnitTestBase
{
    [Theory]
    [InlineData(" Pumps ", "Pumps")]
    [InlineData("Pu\0mps", "Pumps")]
    [InlineData("\u0001Pumps\u007f\u0090", "Pumps")]
    [InlineData("Pumps\r\nfor\twells", "Pumps for wells")]
    [InlineData("\0 \0", null)]
    [InlineData(" ", null)]
    [InlineData(null, null)]
    public void Given_A_Value_It_Is_Trimmed_And_Free_Of_Control_Characters(string? value, string? expected)
    {
        // Act
        var cleaned = MetadataText.Clean(value);

        // Assert
        cleaned.Should().Be(expected);
    }

    [Fact]
    public void Given_A_Value_Longer_Than_The_Limit_It_Is_Cut()
    {
        // Act
        var cleaned = MetadataText.Clean("\0" + new string('a', MetadataText.MaxLength + 1));

        // Assert
        cleaned.Should().Be(new string('a', MetadataText.MaxLength));
    }

    [Fact]
    public void Given_An_Emoji_Across_The_Limit_It_Is_Left_Out_Whole()
    {
        // Arrange
        var kept = new string('a', MetadataText.MaxLength - 1);

        // Act
        var cleaned = MetadataText.Clean(kept + "😀");

        // Assert
        cleaned.Should().Be(kept);
    }
}
