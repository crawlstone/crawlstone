using Flint.Features.Content.Dom;
using Flint.Features.Content.MainContent;

namespace Flint.Tests.Features.Content.MainContent;

public class BoilerplateTests : UnitTestBase
{
    [Theory]
    [InlineData("<div id=\"header\">x</div>", "")]
    [InlineData("<div class=\"footer\">x</div>", "")]
    [InlineData("<div class=\"site-sidebar\">x</div>", "")]
    [InlineData("<div role=\"navigation\">x</div>", "")]
    [InlineData("<div class=\"card-header\">x</div>", "<div class=\"card-header\">x</div>")]
    public void Given_A_Block_It_Is_Stripped_By_Its_Name(string block, string expected)
    {
        // Arrange
        const string text = "<p>the text that is by far the most of this page</p>";
        var document = HtmlDom.Parse(text + block, Ct);

        // Act
        Boilerplate.Strip(document.Body!, Ct);

        // Assert
        document.Body!.InnerHtml.Should().Be(text + expected);
    }
}
