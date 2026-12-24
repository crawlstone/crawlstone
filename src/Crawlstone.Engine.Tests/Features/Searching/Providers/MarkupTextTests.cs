using Crawlstone.Engine.Features.Searching.Providers;

namespace Crawlstone.Engine.Tests.Features.Searching.Providers;

public class MarkupTextTests : UnitTestBase
{
    [Theory]
    [InlineData("<strong>Zirben</strong> &amp; Holz", "Zirben & Holz")]
    [InlineData("a<script>alert(1)</script>b<!-- c -->", "ab")]
    [InlineData("1 < 2 and &lt;b&gt;", "1 < 2 and <b>")]
    [InlineData("<img src=x onerror=alert(1)>", "")]
    [InlineData("one<br/>two", "one two")]
    [InlineData("<STRONG class=\"x\">List&lt;T&gt;</STRONG> Class", "List<T> Class")]
    [InlineData("List<T> Class, Dictionary<string, int> and <TBase>", "List<T> Class, Dictionary<string, int> and <TBase>")]
    [InlineData("How to use the <a> tag", "How to use the <a> tag")]
    [InlineData("std::vector<s> and </i>", "std::vector<s> and </i>")]
    [InlineData("<b>The</b> <i> element", "The <i> element")]
    [InlineData("a<wbr>b <span class=x>c", "ab c")]
    [InlineData(null, null)]
    public void Given_A_Text_With_Markup_Its_Words_Stay(string? markup, string? expected)
    {
        // Act
        var plain = MarkupText.PlainOf(markup);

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
        var markup = string.Concat(Enumerable.Repeat(opening, 10_000));

        // Act
        var read = () => MarkupText.PlainOf(markup);

        // Assert
        read.Should().NotThrow();
    }
}
