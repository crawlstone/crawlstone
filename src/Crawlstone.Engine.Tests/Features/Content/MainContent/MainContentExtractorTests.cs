using Crawlstone.Engine.Features.Content.Dom;
using Crawlstone.Engine.Features.Content.MainContent;

namespace Crawlstone.Engine.Tests.Features.Content.MainContent;

public class MainContentExtractorTests : UnitTestBase
{
    private static readonly string Prose = string.Concat(
        Enumerable.Repeat("The pump lifts water from the well, and it does so quietly. ", 12));

    private static readonly string Other = string.Concat(
        Enumerable.Repeat("The bucket hangs on a chain, and the chain on a wheel. ", 12));

    [Fact]
    public void Given_A_Marked_Main_Element_Menus_And_Footers_Are_Left_Out()
    {
        // Arrange
        var html = $"<nav><a href=/>Home</a></nav><main><p>{Prose}</p><div class=share-bar>Share</div></main>"
            + "<footer>Imprint</footer>";

        // Act
        var content = Extracted(html);

        // Assert
        content.Should().Contain("lifts water");
        content.Should().NotContain("Home");
        content.Should().NotContain("Share");
        content.Should().NotContain("Imprint");
    }

    [Fact]
    public void Given_A_Main_Element_With_A_Fraction_Of_The_Text_The_Content_Beside_It_Is_Kept()
    {
        // Arrange
        var html = $"<main><p>Short teaser.</p></main><div class=post><p>{Prose}</p><p>{Prose}</p></div>";

        // Act
        var content = Extracted(html);

        // Assert
        content.Should().Contain("lifts water");
    }

    [Fact]
    public void Given_Content_Inside_Boilerplate_Names_It_Is_Not_Lost()
    {
        // Arrange
        var html = $"<div class=has-sidebar><div class=related><p>{Prose}</p></div></div>";

        // Act
        var content = Extracted(html);

        // Assert
        content.Should().Contain("lifts water");
    }

    [Fact]
    public void Given_Only_Menus_Besides_A_Few_Words_The_Cleaned_Body_Is_Taken()
    {
        // Arrange
        var html = $"<nav><a href=/a>{Prose}</a></nav><nav><a href=/b>{Prose}</a></nav><p>404</p>";

        // Act
        var content = Extracted(html);

        // Assert
        content.Should().Contain("lifts water");
        content.Should().Contain("404");
    }

    [Fact]
    public void Given_A_Whole_Body_Taken_The_Content_Holds_No_Body_Of_Its_Own()
    {
        // Act
        var content = Extracted("<nav><a href=/>Home</a></nav><div><p>A short page.</p></div>");

        // Assert
        content.Should().Be("<div><p>A short page.</p></div>");
    }

    [Fact]
    public void Given_The_Heading_Outside_The_Content_It_Goes_In_Front()
    {
        // Arrange
        var html = $"<header><h1>Well pumps</h1></header><main><p>{Prose}</p></main>";

        // Act
        var content = Extracted(html, "Well pumps | Example");

        // Assert
        content.Should().StartWith("<h1>Well pumps</h1>");
    }

    [Theory]
    [InlineData("has-sidebar")]
    [InlineData("with-sidebar")]
    [InlineData("no-sidebar")]
    [InlineData("content-sidebar")]
    [InlineData("list-container--with-sidebar")]
    [InlineData("section-social-responsibility")]
    [InlineData("product-related-info")]
    [InlineData("menu-of-the-week")]
    public void Given_Sentences_In_A_Box_Named_Like_A_Frame_They_Are_Kept(string name)
    {
        // Arrange
        var html = $"<div><p>{Other}</p><p>{Other}</p></div><div class={name}><p>{Prose}</p></div>";

        // Act
        var content = Extracted(html);

        // Assert
        content.Should().Contain("lifts water");
    }

    [Theory]
    [InlineData("sidebar", "<ul><li><a href=/a>Latest</a></li></ul><p>Read on.</p>")]
    [InlineData("social-links", "<a href=/a>Follow us</a> on all channels")]
    [InlineData("cookie-banner", "<p>We use cookies to run this page, and to see which parts of it are read the most.</p>")]
    [InlineData("newsletter-signup", "<p>Once a month the latest news of wells and pumps, straight into your inbox.</p>")]
    public void Given_A_Frame_Of_This_Name_It_Is_Left_Out(string name, string inside)
    {
        // Act
        var content = Extracted($"<div><p>{Prose}</p></div><div class={name}>{inside}</div>");

        // Assert
        content.Should().Be($"<div><p>{Prose}</p></div>");
    }

    [Fact]
    public void Given_A_Menu_With_A_Content_Of_Its_Own_The_Main_Element_Is_The_Content()
    {
        // Arrange
        var menu = $"<header><div class=content><p>{Other}</p><p>{Other}</p></div></header>";

        // Act
        var content = Extracted($"{menu}<main id=content><p>{Prose}</p></main>");

        // Assert
        content.Should().Be($"<main id=\"content\"><p>{Prose}</p></main>");
    }

    // Each of these went without a word, or let a menu push the page out
    [Theory]
    [InlineData("<div id=content><main><p>{prose}</p></main><table><tr><td>{facts}</td></tr></table></div>", "Weight 20 kg")]
    [InlineData("<header class=hero><h1>Wells</h1><p>{prose}</p></header><main><p>{lead}</p></main>", "lifts water")]
    [InlineData("<header><div class=content>{links}</div></header><main>{links}<p>A short word on it.</p></main>", "A short word")]
    [InlineData("<div>{short}</div><article><p>{other}</p></article><article><p>{other}</p></article>", "Short but ours")]
    [InlineData("<article><header><h2><a href=/a>A linked title</a></h2></header><p>{prose}</p></article>", "A linked title")]
    [InlineData("<main><p>{prose}</p><aside><h3><a href=/a>First</a></h3><h3><a href=/b>Second</a></h3></aside></main>", "Second")]
    [InlineData("<article><header><h1>The title</h1></header><main><p>{prose}</p></main></article>", "The title")]
    [InlineData("<nav><h1>The only title</h1><a href=/>Home</a></nav><main><p>{prose}</p></main>", "The only title")]
    [InlineData("<main><p>{prose}</p><section class=socialPlatformsSection>{cards}</section></main>", "Card 7")]
    [InlineData("<main><p>{prose}</p><div class=sidebar><h3><a href=/a>First</a></h3><a href=/b><h3>Second</h3></a></div></main>", "Second")]
    [InlineData("<p>{prose}</p><div class=module><header><h2>Science</h2></header><p>{other}</p></div>", "Science")]
    [InlineData("<main>{news}</main><section>{news}<h2><a href=/z>The last headline</a></h2></section>", "The last headline")]
    [InlineData("<article class='post category-cookies'><p>{prose}{prose}</p><p>{prose}{prose}</p></article><div>{short}{short}{short}{short}</div>", "lifts water")]
    [InlineData("<div class=cookie-policy><p>{prose}{prose}</p><p>{prose}{prose}</p></div><div>{short}{short}{short}{short}</div>", "lifts water")]
    [InlineData("<h1>Pumps</h1><p>{prose}</p><div class='product-grid with-nav'>{links}{links}</div>", "A range of pumps")]
    [InlineData("<p>{prose}</p><div class=tab-content id=nav-tabContent>{links}</div>", "A range of pumps")]
    [InlineData("<main><p>Short.</p><div class=newsletter><p>{other}</p></div></main><div><p>{prose}</p></div>", "lifts water")]
    [InlineData("<div><p>{prose}</p><p>{prose}</p></div><div class=content-sidebar>{table}</div>", "Weight 20 kg")]
    [InlineData("<div><p>{prose}</p><p>{prose}</p></div><div class=product-related-info>{table}</div>", "Weight 20 kg")]
    [InlineData("<article><p>{other}</p><p>{other}</p><p class=paywall>{prose}</p></article>", "lifts water")]
    [InlineData("<p>{other}</p><ul><li class='product product_cat-cookies'><h2>Oat cookie</h2></li></ul>", "Oat cookie")]
    [InlineData("<p>{other}</p><p><a class=skip-lazy href=/manual.pdf>Download the manual</a></p>", "Download the manual")]
    [InlineData("<p>{prose}</p><p>{prose}</p><table class=share-price><tr><th>Day</th></tr><tr><td>{facts}</td></tr></table>", "Weight 20 kg")]
    [InlineData("<p>{prose}</p><table class=share-price><tr><th>Close</th></tr><tr><td>12.80</td></tr></table>", "12.80")]
    [InlineData("<main>{more}</main><section>{more}<h3>Flood closes a bridge</h3><a href=/b>Read more</a></section>", "Flood closes a bridge")]
    [InlineData("<section id=mwAds><p>{prose}</p></section><p>{other}</p><p>{other}</p>", "lifts water")]
    public void Given_Text_Of_The_Page_Beside_What_Is_Marked_It_Is_Kept(string html, string expected)
    {
        // Act
        var content = Extracted(Filled(html));

        // Assert
        content.Should().Contain(expected);
    }

    [Theory]
    [InlineData("<main><p>{prose}</p></main><div class=related-posts>{excerpts}</div>")]
    [InlineData("<div><p>{prose}</p><p>{prose}</p></div><div class=related-posts>{excerpts}</div>")]
    [InlineData("<div><p>{prose}</p><p>{prose}</p><p>{prose}</p><p>{prose}</p></div><ol class=commentlist><li>{talk}</li></ol>")]
    [InlineData("<main><p>{prose}</p></main><section id=consentBanner><p>Another page: we use cookies here.</p></section>")]
    [InlineData("<main><p>{prose}</p><div class=sidebar><h3>Pages</h3><a href=/x>Another page</a><h3>More</h3><a href=/y>More</a></div></main>")]
    [InlineData("<a class=skip-link href=#x>Another page</a><div><p>{prose}</p></div>")]
    [InlineData("<div class=prompt-to-accept><p>Another page: {lead}</p></div><div><p>{prose}</p><p>{prose}</p></div>")]
    [InlineData("<main><p>{prose}</p></main><section><h2><a href=/x>Another page</a></h2><h2><a href=/y>One more</a></h2></section>")]
    [InlineData("<div><p>{prose}</p><p>{prose}</p></div><div id=mobile-nav><a href=/x>Another page</a></div>")]
    public void Given_What_Belongs_To_No_Page_It_Is_Left_Out(string html)
    {
        // Act
        var content = Extracted(Filled(html));

        // Assert
        content.Should().NotContain("Another page");
    }

    private static string Filled(string html) =>
        html
            .Replace("{prose}", Prose)
            .Replace("{other}", Other)
            .Replace("{lead}", "A pump for each depth, and a word on what it costs, comes with every one of our wells in the valley, and with those outside of it as well.")
            .Replace("{table}", "<table><tr><th>What</th></tr><tr><td>{facts}</td></tr></table>")
            .Replace("{facts}", string.Concat(Enumerable.Repeat("Weight 20 kg<br>", 60)))
            .Replace("{short}", string.Concat(Enumerable.Repeat("<p>Short but ours, and it counts.</p>", 20)))
            .Replace("{links}", string.Concat(Enumerable.Repeat("<a href=/x>A range of pumps</a> ", 40)))
            .Replace("{cards}", string.Concat(Enumerable.Range(0, 20).Select(number =>
                $"<h3><a href=/x>Card {number}</a></h3><p>What this card says about pumps, in the first of its sentences, and in full.</p>"
                + "<p>By Ada of the wells, eight minutes to read</p>")))
            .Replace("{more}", string.Concat(Enumerable.Repeat("<h3>News of the valley</h3><p>A line.</p><a href=/n>Read more</a>", 6)))
            .Replace("{news}", string.Concat(Enumerable.Repeat("<h2><a href=/n>News of the valley</a></h2><p>A line.</p>", 8)))
            .Replace("{talk}", string.Concat(Enumerable.Repeat("<p>Another page of talk about it.</p>", 200)))
            .Replace("{excerpts}", string.Concat(Enumerable.Repeat(
                "<h3><a href=/x>Another page</a></h3><p>What that one says about pumps, in the first of its sentences, cut short.</p>", 4)));

    [Fact]
    public void Given_Text_Between_The_Teasers_Of_A_Page_It_Is_Kept()
    {
        // Arrange
        var teaser = $"<article><p>{Other}</p></article>";

        // Act
        var content = Extracted($"<div><p>{Prose}</p></div>{teaser}{teaser}");

        // Assert
        content.Should().Contain("lifts water");
    }

    [Fact]
    public void Given_A_Content_Inside_An_Article_The_Article_Keeps_Its_Title()
    {
        // Arrange
        var html = $"<p>Home</p><article><header><h1>Wells</h1></header><div class=content><p>{Prose}</p></div></article>";

        // Act
        var content = Extracted(html);

        // Assert
        content.Should().StartWith("<article><header><h1>Wells</h1></header>");
    }

    [Fact]
    public void Given_A_Title_With_A_Sentence_Above_The_Content_Both_Are_Kept()
    {
        // Arrange
        const string lead = "<header><h1>Wells</h1><p>All that the valley knows about digging, lining and covering a well of its own.</p></header>";

        // Act
        var content = Extracted($"{lead}<div><p>{Prose}</p></div>");

        // Assert
        content.Should().StartWith(lead);
    }

    [Fact]
    public void Given_The_Heading_Inside_Another_Of_The_Content_It_Still_Goes_In_Front()
    {
        // Arrange
        var html = $"<header><h1>Pumps</h1></header><main><h2>Basic pumps</h2><p>{Prose}</p></main>";

        // Act
        var content = Extracted(html, "Pumps - Example");

        // Assert
        content.Should().StartWith("<h1>Pumps</h1>");
    }

    [Fact]
    public void Given_A_Menu_Longer_Than_The_Article_Beside_It_The_Menu_Is_Left_Out()
    {
        // Arrange
        var links = string.Concat(Enumerable.Repeat("<li><a href=/part>Another part of the manual</a></li>", 100));
        var html = $"<aside><ul>{links}</ul></aside><main><p>{Prose}</p><p>{Prose}</p></main>";

        // Act
        var content = Extracted(html);

        // Assert
        content.Should().Contain("lifts water");
        content.Should().NotContain("Another part");
    }

    private string Extracted(string html, string? title = null)
    {
        var document = HtmlDom.Parse(html, Ct);
        MainContentExtractor.Extract(document, title, Ct);

        return document.Body!.InnerHtml;
    }
}
