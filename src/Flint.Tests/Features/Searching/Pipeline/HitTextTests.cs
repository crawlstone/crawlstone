using Flint.Features.Searching.Pipeline;

namespace Flint.Tests.Features.Searching.Pipeline;

public class HitTextTests : UnitTestBase
{
    [Theory]
    [InlineData("<strong>Zirben</strong> &amp; Holz", "Zirben & Holz")]
    [InlineData("a<script>alert(1)</script>b<!-- c -->", "ab")]
    [InlineData("1 < 2 and &lt;b&gt;", "1 < 2 and <b>")]
    [InlineData("two\r\n\tlines\u0000&#0;here\u202E", "two lines here")]
    [InlineData("<img src=x onerror=alert(1)>", null)]
    public void Given_A_Text_Of_A_Provider_It_Is_Plain_And_Of_One_Line(string text, string? expected)
    {
        // Act
        var plain = HitText.Of(text, 100);

        // Assert
        plain.Should().Be(expected);
    }

    [Theory]
    [InlineData("<!--")]
    [InlineData("<script>")]
    [InlineData("<a ")]
    public void Given_A_Text_Built_To_Stall_The_Reading_It_Still_Ends(string opening)
    {
        // Arrange
        var text = string.Concat(Enumerable.Repeat(opening, 10_000));

        // Act
        var read = () => HitText.Of(text, 100);

        // Assert
        read.Should().NotThrow();
    }

    [Fact]
    public void Given_A_Long_Text_It_Is_Cut_Without_Halving_A_Character()
    {
        // Act
        var cut = HitText.Of("ab\U0001F332cd", 3);

        // Assert
        cut.Should().Be("ab…");
    }
}
