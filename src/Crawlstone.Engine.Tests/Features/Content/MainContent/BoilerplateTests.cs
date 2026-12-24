using Crawlstone.Engine.Features.Content.Dom;
using Crawlstone.Engine.Features.Content.MainContent;

namespace Crawlstone.Engine.Tests.Features.Content.MainContent;

public class BoilerplateTests : UnitTestBase
{
    [Theory]
    [InlineData("<div id=\"header\">x</div>", "")]
    [InlineData("<div class=\"footer\">x</div>", "")]
    [InlineData("<div class=\"site-sidebar\">x</div>", "")]
    [InlineData("<div role=\"navigation\">x</div>", "")]
    [InlineData("<div class=\"related\">x</div>", "")]
    [InlineData("<div id=\"related-links\"><h2>More</h2>x</div>", "")]
    [InlineData("<div id=\"cookie-banner\"><h2>We use cookies</h2>x</div>", "")]
    [InlineData("<div id=\"comments\"><h2>3 Comments on this</h2>x</div>", "")]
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

    // Names that belong to the words of a page, not to its frame
    [Theory]
    [InlineData("<h2 class=\"sharing\">Sharing a well</h2>")]
    [InlineData("<h2><a class=\"header\" href=\"#x\">Valves</a></h2>")]
    [InlineData("<h4 id=\"Header\">type Header</h4>")]
    [InlineData("<div id=\"s-related-objects\"><h2>2.1. Related objects</h2>x</div>")]
    [InlineData("<div id=\"share-your-work\"><h2>Share your work!</h2>x</div>")]
    [InlineData("<div id=\"cookies-sessions\"><h2>Cookies &amp; sessions</h2>x</div>")]
    [InlineData("<div id=\"related-objects\"><h2>Related objects</h2>x</div>")]
    [InlineData("<div id=\"FOR-UPDATE-SHARE\"><h2>The share lock</h2>x</div>")]
    [InlineData("<div id=\"SQL-FOR-UPDATE-SHARE\"><h3>The Locking Clause</h3>x</div>")]
    [InlineData("<article><div class=\"quickview__sidebar\"><p>Yield: 3 loaves</p></div></article>")]
    [InlineData("<main><div role=\"banner\"><p>Serves 6</p></div></main>")]
    [InlineData("<article><header><h1>x</h1>By <a href=\"/a\">Ada of the wells</a></header></article>")]
    [InlineData("<div class=\"dropdown\"><p>Winter</p></div>")]
    [InlineData("<table><tbody><tr class=\"header\"><td>x</td></tr></tbody></table>")]
    [InlineData("<dl><dt id=\"cookie\">cookie</dt><dd>x</dd></dl>")]
    [InlineData("<p>Two cups of <a class=\"product-modal\" href=\"/x\">flour</a></p>")]
    [InlineData("<ul class=\"product-reviews-comments\"><li>x</li></ul>")]
    [InlineData("<blockquote>x<footer>a miller</footer></blockquote>")]
    [InlineData("<article><header><h1>x</h1><time>May 12</time></header></article>")]
    [InlineData("<article><aside class=\"ingredients\"><p>300 g flour</p></aside></article>")]
    public void Given_A_Name_That_Is_Part_Of_The_Text_Nothing_Is_Stripped(string block)
    {
        // Arrange
        const string text = "<p>the text that is by far the most of this page, longer than whatever comes below it</p>";
        var document = HtmlDom.Parse(text + block, Ct);

        // Act
        Boilerplate.Strip(document.Body!, Ct);

        // Assert
        document.Body!.InnerHtml.Should().Be(text + block);
    }

    [Theory]
    [InlineData("<article><header><a href=\"/\">Home</a></header></article>")]
    [InlineData("<article><div class=\"sidebar\"><a href=\"/x\">Read this as well</a></div></article>")]
    [InlineData("<article><div id=\"topics-dropdown\"><a href=\"/x\">Topics</a></div></article>")]
    [InlineData("<article><ul class=\"version-switcher\"><li><a href=\"/5\">5.0</a></li></ul></article>")]
    [InlineData("<article><aside><a href=\"/x\">Read this as well</a></aside></article>")]
    public void Given_Little_But_Links_In_An_Article_They_Are_Stripped(string block)
    {
        // Arrange
        const string text = "<p>the text that is by far the most of this page</p>";
        var document = HtmlDom.Parse(text + block, Ct);

        // Act
        Boilerplate.Strip(document.Body!, Ct);

        // Assert
        document.Body!.InnerHtml.Should().Be(text + "<article></article>");
    }
}
