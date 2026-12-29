using Crawlstone.Engine.Content.Cleanup;
using Crawlstone.Engine.Content.Dom;

namespace Crawlstone.Engine.Tests.Content.Cleanup;

public class PageCleanerTests : UnitTestBase
{
    [Theory]
    [InlineData("<p>text</p><script>x()</script><style>p{}</style><template><p>t</p></template>", "<p>text</p>")]
    [InlineData("<p>text</p><!-- note --><object></object><iframe src=\"https://ads.example.test/\"></iframe>",
        "<p>text</p>")]
    [InlineData("<p>a long visible text</p><div hidden>no</div><div style=\"color:red; Display : none\">no</div>",
        "<p>a long visible text</p>")]
    [InlineData("<p>a long visible text</p><i aria-hidden=\"true\">no</i>", "<p>a long visible text</p>")]
    [InlineData("<p>a <svg><title>star</title><path/></svg></p>", "<p>a star</p>")]
    [InlineData("<form><label>Name</label><input><button>Go</button><p>kept</p></form>",
        "<form><p>kept</p></form>")]
    [InlineData("<p>text</p><video>Your browser plays no video.</video>", "<p>text</p>Your browser plays no video.")]
    [InlineData("<h3><button>Why?</button></h3>", "<h3>Why?</h3>")]
    [InlineData("<h2>Title<a class=\"headerlink\" href=\"#t\">¶</a><span class=\"mw-editsection\">[edit]</span></h2>",
        "<h2>Title</h2>")]
    [InlineData("<p><math><mi>x</mi><annotation encoding=\"application/x-tex\">x^2</annotation></math></p>",
        "<p><span class=\"crawlstone-formula\">$x^2$</span></p>")]
    [InlineData("<p><math data-mw='{\"body\":{\"extsrc\":\"x^3\"}}'><mi>x</mi></math></p>",
        "<p><span class=\"crawlstone-formula\">$x^3$</span></p>")]
    [InlineData("<p><math data-mw='{\"body\":{\"extsrc\":\"a\\u0000b\\ud800\"}}'><mi>x</mi></math></p>",
        "<p><span class=\"crawlstone-formula\">$ab$</span></p>")]
    [InlineData("<p><math data-mw='[1' alttext=\"x^4\"><mi>x</mi></math></p>",
        "<p><span class=\"crawlstone-formula\">$x^4$</span></p>")]
    [InlineData("<h2>Pumps <button>Copy link</button></h2>", "<h2>Pumps </h2>")]
    [InlineData("<table><tbody><tr><td>a long visible text</td></tr></tbody><tbody hidden=\"\"><tr><td>x</td></tr></tbody></table>",
        "<table><tbody><tr><td>a long visible text</td></tr></tbody><tbody hidden=\"\"><tr><td>x</td></tr></tbody></table>")]
    [InlineData("<p><i aria-hidden=\"true\">Art. 8, <a href=\"/l\">No. 210</a></i><i class=\"sr-only\">Article 8</i> The law</p>",
        "<p><i>Art. 8, <a href=\"/l\">No. 210</a></i> The law</p>")]
    [InlineData("<p>The long text. <span style=\"display: none\"><math alttext=\"{\\displaystyle x}\"><mi>x</mi></math></span></p>",
        "<p>The long text. <span style=\"display: none\"><span class=\"crawlstone-formula\">$x$</span></span></p>")]
    [InlineData("<p>The long text of it. <math alttext=\"{\\displaystyle a}+{b}\"></math></p>",
        "<p>The long text of it. <span class=\"crawlstone-formula\">${\\displaystyle a}+{b}$</span></p>")]
    [InlineData("<p>The longest text of the page</p><div hidden>Old draft <math alttext=\"x\"></math></div>",
        "<p>The longest text of the page</p>")]
    [InlineData("<h2><span>Reviews by buyers</span><button>Write a review now</button></h2>", "<h2><span>Reviews by buyers</span></h2>")]
    [InlineData("<p><span class=\"crawlstone-formula\">_x_</span></p>", "<p><span>_x_</span></p>")]
    [InlineData("<h3><button>Shipping and returns</button> <i>New</i></h3>", "<h3>Shipping and returns <i>New</i></h3>")]
    [InlineData("<p>a long visible text <b aria-hidden=\"true\">4.8</b><i class=\"sr-only\">Rated 4.8 out of 5 from 1,204 reviews</i></p>",
        "<p>a long visible text <i class=\"sr-only\">Rated 4.8 out of 5 from 1,204 reviews</i></p>")]
    [InlineData("<p>x</p><div aria-hidden=\"true\"><p>In winter the pump is drained through a small tap at the foot of the cylinder.</p></div>",
        "<p>x</p><div aria-hidden=\"true\"><p>In winter the pump is drained through a small tap at the foot of the cylinder.</p></div>")]
    [InlineData("<p>a long visible text, longer than the copy that a slider makes of its first slide, to go round</p>"
        + "<div class=\"slick-cloned\" aria-hidden=\"true\">In winter the pump is drained through a small tap at the foot of it.</div>",
        "<p>a long visible text, longer than the copy that a slider makes of its first slide, to go round</p>")]
    [InlineData("<p>The well is deep, and the pump that stands on it lifts all of its water up to the house.</p><div aria-hidden=\"true\"><p>Slack</p><p>Connecting</p><p>Inbox</p><p>All issues</p><p>My issues</p>"
        + "<p>Projects of the team</p><p>Favourites</p></div>", "<p>The well is deep, and the pump that stands on it lifts all of its water up to the house.</p>")]
    [InlineData("<p><b aria-hidden=\"true\">The first part of the law, with all of its sections and what they say about wells.</b>"
        + "<i class=\"sr-only\">1</i> and so on, for ever and ever</p>",
        "<p><b>The first part of the law, with all of its sections and what they say about wells.</b> and so on, for ever and ever</p>")]
    [InlineData("<p>The well is deep, and the pump that stands on it lifts all of its water.</p><p aria-hidden=\"true\">The well is deep, "
        + "and the pump that stands on it lifts all of its water.</p>",
        "<p>The well is deep, and the pump that stands on it lifts all of its water.</p>")]
    [InlineData("<p><b aria-hidden=\"true\">12 euros</b><i class=\"sr-only\">Add this product to the cart of your next order</i></p>",
        "<p><b>12 euros</b><i class=\"sr-only\">Add this product to the cart of your next order</i></p>")]
    [InlineData("<p><b aria-hidden=\"true\">$5</b><i class=\"sr-only\">Add the $50 bundle to your basket</i></p>",
        "<p><b>$5</b><i class=\"sr-only\">Add the $50 bundle to your basket</i></p>")]
    [InlineData("<p>a <svg role=\"img\" aria-label=\"Acme\"><path/></svg></p>", "<p>a Acme</p>")]
    [InlineData("<p>a long visible text <span role=\"tooltip\">hint</span></p>", "<p>a long visible text </p>")]
    [InlineData("<p><span aria-hidden=\"true\">§ 1</span><span class=\"sr-only\">Section one</span> The law</p>",
        "<p><span>§ 1</span> The law</p>")]
    [InlineData("<p>a long visible text <i aria-hidden=\"true\">★★</i><i class=\"sr-only\">2 of 5</i></p>",
        "<p>a long visible text <i class=\"sr-only\">2 of 5</i></p>")]
    [InlineData("<button><h3>Pumps</h3></button><div role=\"heading\"><button>Care</button></div><button>More</button>",
        "<h3>Pumps</h3><div role=\"heading\">Care</div>")]
    [InlineData("<div><button><b>Does it freeze?</b></button><p>No.</p></div>",
        "<div><p><b>Does it freeze?</b></p><p>No.</p></div>")]
    [InlineData("<p>Text.<a class=\"pilcrow\" href=\"#p1\">¶</a></p>", "<p>Text.</p>")]
    public void Given_What_No_Reader_Sees_It_Is_Removed(string html, string expected)
    {
        // Act
        var cleaned = Cleaned(html);

        // Assert
        cleaned.Should().Be(expected);
    }

    [Fact]
    public void Given_Many_Short_Lines_Kept_From_A_Screen_Reader_They_Stay()
    {
        // Arrange
        var rows = string.Concat(Enumerable.Repeat("<li>Monday from 9:00 to 17:00</li>", 5));
        var text = string.Concat(Enumerable.Repeat("The well is deep, and the pump lifts all of its water. ", 20));

        // Act
        var cleaned = Cleaned($"<p>{text}</p><div aria-hidden=\"true\"><ul>{rows}</ul></div>");

        // Assert
        cleaned.Should().Contain("Monday");
    }

    [Fact]
    public void Given_A_Hidden_Wrapper_Around_Most_Of_The_Page_It_Stays()
    {
        // Arrange
        const string html = "<div aria-hidden=\"true\"><p>the whole page stands here</p></div><p>modal</p>";

        // Act
        var cleaned = Cleaned(html);

        // Assert
        cleaned.Should().Be(html);
    }

    [Theory]
    [InlineData("{ isOpen: location.search === '?404' }", "isOpen")]
    [InlineData("{ from: new URLSearchParams(location.search).get('from') === '404' }", " from ")]
    [InlineData("{ wasOpen: true, open: false }", "open")]
    public void Given_A_Box_Of_Alpine_That_Opens_Itself_It_Is_Removed(string state, string shown)
    {
        // Act
        var cleaned = Cleaned(
            $"<p>a long visible text</p><div x-data=\"{state}\" x-show=\"{shown}\" x-cloak>Page not found</div>");

        // Assert
        cleaned.Should().Be("<p>a long visible text</p>");
    }

    [Theory]
    [InlineData("<div x-data=\"{ open: false }\"><b>Does it freeze?</b><p x-show=\"open\" x-cloak>No.</p></div>")]
    [InlineData("<div x-data=\"{ open: true }\" x-show=\"open\" x-cloak>Closed on Monday</div>")]
    [InlineData("<div x-data=\"{ 'open': true }\" x-show=\"open\" x-cloak>Closed on Monday</div>")]
    [InlineData("<div x-data=\"{ busy: false }\" x-show=\"!busy\" x-cloak>Prices</div>")]
    [InlineData("<div x-data=\"{ busy: false }\" x-show=\"tab === 1\" x-cloak>Prices</div>")]
    [InlineData("<div x-data=\"{ open: false }\" x-show=\"open\">Prices</div>")]
    [InlineData("<div x-data=\"prices()\" x-cloak>Prices</div>")]
    [InlineData("<div x-data=\"{ on: false }\" x-init=\"on = true\" x-show=\"on\" x-cloak>Prices</div>")]
    [InlineData("<div x-data=\"{ on: false }\" x-intersect.once=\"on = true\" x-show=\"on\" x-cloak>Prices</div>")]
    [InlineData("<div x-data=\"{ on: false, init() { this.on = true } }\" x-show=\"on\" x-cloak>Prices</div>")]
    [InlineData("<div x-data=\"{ on: false }\" @load.window=\"on = true\" x-show=\"on\" x-cloak>Prices</div>")]
    [InlineData("<div x-data=\"{ on: false }\" x-show=\"on\" x-cloak><b x-init=\"on = true\"></b>Prices</div>")]
    [InlineData("<div x-data=\"{ on: window.innerWidth > 768 }\" x-show=\"on\" x-cloak>Prices</div>")]
    [InlineData("<div x-data=\"{ on: !0 }\" x-show=\"on\" x-cloak>Prices</div>")]
    [InlineData("<div x-data=\"{ tab: 'all' }\" x-show=\"tab\" x-cloak>Prices</div>")]
    [InlineData("<div x-data=\"{ tab: 'all' }\" x-show=\"tab === 'all'\" x-cloak>Prices</div>")]
    public void Given_A_Part_Of_Alpine_That_May_Be_Content_It_Stays(string part)
    {
        // Act
        var cleaned = Cleaned("<p>a long visible text, longer than what may be hidden</p>" + part);

        // Assert
        cleaned.Should().EndWith("</div>");
        cleaned.Should().ContainAny("No.", "Monday", "Prices");
    }

    [Fact]
    public void Given_A_Hidden_Tab_Panel_It_Stays()
    {
        // Arrange
        const string html = "<p>a long visible text</p><div role=\"tabpanel\" hidden=\"\">pip</div>";

        // Act
        var cleaned = Cleaned(html);

        // Assert
        cleaned.Should().Be(html);
    }

    [Theory]
    [InlineData("<div class=\"accordion-body\" hidden=\"\">answer</div>")]
    [InlineData("<div class=\"faq-panel\" style=\"display:none\">answer</div>")]
    public void Given_A_Closed_Accordion_Its_Answer_Stays(string answer)
    {
        // Arrange
        var html = "<p>a long visible question stands here</p>" + answer;

        // Act
        var cleaned = Cleaned(html);

        // Assert
        cleaned.Should().Be(html);
    }

    [Theory]
    [InlineData(false, "<p>x</p>the page behind noscript")]
    [InlineData(true, "<p>x</p>")]
    public void Given_A_Noscript_Longer_Than_The_Page_It_Is_Content_Without_Scripts(bool rendered, string expected)
    {
        // Act
        var cleaned = Cleaned("<p>x</p><noscript>the page behind noscript</noscript>", rendered);

        // Assert
        cleaned.Should().Be(expected);
    }

    [Theory]
    [InlineData("<iframe src=\"https://www.youtube.com/embed/abc\" title=\"Tour\"></iframe>",
        "<p><a href=\"https://www.youtube.com/embed/abc\">Tour</a></p>")]
    [InlineData("<video src=\"https://example.test/v.mp4\"></video>",
        "<p><a href=\"https://example.test/v.mp4\">https://example.test/v.mp4</a></p>")]
    [InlineData("<audio src=\"https://example.test/a.mp3\"><source src=\"https://example.test/b.mp3\"></audio>",
        "<p><a href=\"https://example.test/a.mp3\">https://example.test/a.mp3</a></p>")]
    [InlineData("<video><source src=\"https://example.test/v.mp4\"></video>",
        "<p><a href=\"https://example.test/v.mp4\">https://example.test/v.mp4</a></p>")]
    public void Given_A_Video_It_Stays_As_A_Link(string html, string expected)
    {
        // Act
        var cleaned = Cleaned(html);

        // Assert
        cleaned.Should().Be(expected);
    }

    [Theory]
    [InlineData("<img src=\"data:image/gif;base64,AA\" data-src=\"/real.png\">", "<img src=\"/real.png\" data-src=\"/real.png\">")]
    [InlineData("<img srcset=\"/s.png 100w, /l.png 900w\">", "<img srcset=\"/s.png 100w, /l.png 900w\" src=\"/l.png\">")]
    [InlineData("<img src=\"/spacer.gif\" data-lazy-src=\"/real.png\">", "<img src=\"/real.png\" data-lazy-src=\"/real.png\">")]
    [InlineData("<picture><source srcset=\"/a.png\"><img><img></picture>",
        "<picture><source srcset=\"/a.png\"><img src=\"/a.png\"></picture>")]
    [InlineData("<picture><source data-srcset=\"/a.webp\" srcset=\"\"><img src=\"/placeholder.svg\" data-src=\"\"></picture>",
        "<picture><source data-srcset=\"/a.webp\" srcset=\"\"><img src=\"/a.webp\" data-src=\"\"></picture>")]
    [InlineData("<div><img src=\"/grey-placeholder.png\"><img srcset=\"/real.png 240w\"></div>",
        "<div><img srcset=\"/real.png 240w\" src=\"/real.png\"></div>")]
    [InlineData("<div><img src=\"/real.png\"><img src=\"/grey-placeholder.png\"></div>", "<div><img src=\"/real.png\"></div>")]
    [InlineData("<div><img src=\"/placeholder-text-in-forms.png\"></div>",
        "<div><img src=\"/placeholder-text-in-forms.png\"></div>")]
    [InlineData("<div><img src=\"/logo-transparent.png\"><img src=\"/real.png\"></div>",
        "<div><img src=\"/logo-transparent.png\"><img src=\"/real.png\"></div>")]
    [InlineData("<div><img src=\"/blank.gif\"><img src=\"/real.png\"></div>", "<div><img src=\"/real.png\"></div>")]
    [InlineData("<div><img src=\"/wheel-spacer-20mm.jpg\"><img src=\"/real.png\"></div>",
        "<div><img src=\"/wheel-spacer-20mm.jpg\"><img src=\"/real.png\"></div>")]
    [InlineData("<div><img src=\"/lazyload/pump.png\"><img src=\"/real.png\"></div>",
        "<div><img src=\"/lazyload/pump.png\"><img src=\"/real.png\"></div>")]
    [InlineData("<div><img src=\"/placeholder.png\" alt=\"Pump\"><img src=\"/real.png\"></div>",
        "<div><img src=\"/placeholder.png\" alt=\"Pump\"><img src=\"/real.png\"></div>")]
    [InlineData("<img alt=\"Pump\">", "Pump")]
    [InlineData("<img src=\"/t.gif\" width=\"1\">", "")]
    [InlineData("<img src=\"data:image/png;base64,AA\" alt=\"Logo\">", "Logo")]
    public void Given_An_Image_Its_Real_Source_Is_Taken(string html, string expected)
    {
        // Act
        var cleaned = Cleaned(html);

        // Assert
        cleaned.Should().Be(expected);
    }

    // AngleSharp goes through all of these at every removal, so none may be in the document that loses nodes
    [Fact]
    public void Given_Scripts_And_Frames_They_Never_Enter_The_Copy_That_Is_Cleaned()
    {
        // Arrange
        const string html = "<head><base href=/><script></script></head><p>a</p><script></script><iframe></iframe>"
            + "<embed><object><p>b</p></object>";

        // Act
        var copy = ReadingCopy.Of(HtmlDom.Parse(html, Ct), Ct);

        // Assert
        copy.QuerySelectorAll("script, iframe, frame, embed, object, base").Should().BeEmpty();
        copy.Body!.InnerHtml.Should().Be("<p>a</p>");
    }

    private string Cleaned(string html, bool rendered = false)
    {
        var document = HtmlDom.Parse("<body>" + html, Ct);
        var rules = new CleaningRules(IsRendered: rendered, RemoveBase64Images: true);

        return PageCleaner.Clean(document, rules, Ct).Body!.InnerHtml;
    }
}
