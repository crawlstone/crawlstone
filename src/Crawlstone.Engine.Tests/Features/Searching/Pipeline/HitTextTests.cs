using Crawlstone.Engine.Features.Searching.Pipeline;

namespace Crawlstone.Engine.Tests.Features.Searching.Pipeline;

public class HitTextTests : UnitTestBase
{
    [Theory]
    [InlineData("List<T> Class if a<b and c>d", "List<T> Class if a<b and c>d")]
    [InlineData("The <b> tag &amp; its &lt;end&gt;", "The <b> tag &amp; its &lt;end&gt;")]
    [InlineData("two\r\n\tlines\u0000here\u202E", "two lines here")]
    [InlineData(" \n ", null)]
    public void Given_A_Plain_Text_It_Keeps_Its_Words_On_One_Line(string text, string? expected)
    {
        // Act
        var plain = HitText.Of(text, 100);

        // Assert
        plain.Should().Be(expected);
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
