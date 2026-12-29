using Crawlstone.Engine.Content.Cleanup;
using Crawlstone.Engine.Content.Dom;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Tests.Content.Cleanup;

public class SelectorFilterTests : UnitTestBase
{
    private const string Page = """
        <div id="a" class="x"><p>one</p><p>two</p></div><section><div><p>three</p></div></section><p>four</p>
        """;

    [Theory]
    [InlineData("p", "one two three four")]
    [InlineData("div p", "one two three")]
    [InlineData("section > p", "")]
    [InlineData("section > div > p", "three")]
    [InlineData("div + section p", "three")]
    [InlineData("div ~ p", "four")]
    [InlineData("#a p:first-child, section p", "one three")]
    [InlineData("div[id=\"a\"] p:not(:first-child)", "two")]
    [InlineData("div p:not(:nth-child(2), .x)", "one three")]
    [InlineData("div p:nth-child(2n+1 of p, .x)", "one three")]
    [InlineData("[title=':has(a b)'], #\\61  p", "one two")]
    public void Given_A_Selector_Its_Matches_Are_Found_In_Document_Order(string selector, string expected)
    {
        // Arrange
        var document = HtmlDom.Parse(Page, Ct);

        // Act
        var found = SelectorMatcher.Select(document.DocumentElement, [selector], Ct);
        var texts = found.Where(element => element.LocalName == "p").Select(element => element.TextContent);

        // Assert
        string.Join(' ', texts).Should().Be(expected);
    }

    [Theory]
    [InlineData("div[[")]
    [InlineData("p >")]
    [InlineData("div:has(p)")]
    [InlineData("p:not(div p)")]
    [InlineData("p:not(:is(div p))")]
    [InlineData("p:n\\6ft(div p)")]
    [InlineData("p:not(div\\, p)")]
    [InlineData("p:not(div\\2c p)")]
    [InlineData("p:not(div\\00002c p)")]
    [InlineData("p:not(div\\\\2c p)")]
    [InlineData("p:nth-child(1 of div\\, p)")]
    [InlineData(".a\\,b:h\\61s(p)")]
    [InlineData("div:h\\61s(p)")]
    [InlineData("div:HAS(p)")]
    [InlineData("div:not(:h\\61s(p))")]
    [InlineData("p:nth-child(1 of div p)")]
    [InlineData("p:nth-last-child(1 of .x, div p)")]
    [InlineData("p:nth-child(1 of :not(:nth-of-type(2)))")]
    [InlineData("p:nth-child(1 of :contains(x))")]
    [InlineData("p:host(div p)")]
    [InlineData("p:host-context(div)")]
    [InlineData("div/* ' */ div p")]
    [InlineData("div/* ' */, p")]
    public void Given_A_Selector_Crawlstone_Does_Not_Support_The_Request_Is_Invalid(string selector)
    {
        // Act
        var thrown = Record.Exception(() => SelectorParser.Parse(selector));

        // Assert
        thrown.Should().BeOfType<CrawlstoneException>();
        ((CrawlstoneException)thrown!).Error.Code.Should().Be(ErrorCode.InvalidRequest);
    }

    [Theory]
    [InlineData(".a\\,b")]
    [InlineData(".w-\\[calc\\(100\\%\\,2px\\)\\]")]
    [InlineData(".a\\,b:not(.x, .y)")]
    [InlineData("p:not(.a\\,b)")]
    public void Given_An_Escaped_Comma_It_Belongs_To_The_Name(string selector)
    {
        // Arrange
        var document = HtmlDom.Parse("<p class='a,b w-[calc(100%,2px)]'>one</p><p class='a b'>two</p>", Ct);
        var expected = selector.StartsWith('p') ? "two" : "one";

        // Act
        var found = SelectorMatcher.Select(document.DocumentElement, [selector], Ct);

        // Assert
        found.Select(element => element.TextContent).Should().Equal(expected);
    }

    [Theory]
    [InlineData("kbd")]
    [InlineData("x-price")]
    [InlineData("a")]
    public void Given_Included_Matches_Within_A_Line_Each_Gets_Its_Own(string name)
    {
        // Arrange
        var document = HtmlDom.Parse($"<p><{name}>one</{name}> of <{name}>two</{name}></p>", Ct);

        // Act
        SelectorFilter.Include(document.Body!, [name], Ct);

        // Assert
        document.Body!.InnerHtml.Should().Be($"<div><{name}>one</{name}></div><div><{name}>two</{name}></div>");
    }

    [Fact]
    public void Given_Included_Rows_They_Stay_In_One_Table()
    {
        // Arrange
        var document = HtmlDom.Parse("<table><tbody><tr><td>one</td></tr><tr><td>two</td></tr></tbody></table>", Ct);

        // Act
        SelectorFilter.Include(document.Body!, ["tr"], Ct);

        // Assert
        document.Body!.InnerHtml.Should().Be("<table><tr><td>one</td></tr><tr><td>two</td></tr></table>");
    }

    [Fact]
    public void Given_Deep_Nesting_A_Long_Selector_Matches_In_Linear_Time()
    {
        // Arrange
        var document = HtmlDom.Parse(string.Concat(Enumerable.Repeat("<div>", 500)) + "<p>x</p>", Ct);

        // Act
        var found = SelectorMatcher.Select(document.DocumentElement, ["section div div div div div p"], Ct);

        // Assert
        found.Should().BeEmpty();
    }

    // Each element is counted through its neighbours, which no token stops
    [Theory]
    [InlineData("p:nth-of-type(2)", 15_000, true)]
    [InlineData("p:first-of-type", 15_000, true)]
    [InlineData("p[title='a of b']", 15_000, false)]
    [InlineData("p:nth-of-type(2)", 1_000, false)]
    [InlineData("b:nth-of-type(2)", 15_000, false)]
    [InlineData("p", 15_000, false)]
    public void Given_A_Selector_That_Counts_Neighbours_It_Has_A_Limit(string selector, int count, bool tooLarge)
    {
        // Arrange
        var document = HtmlDom.Parse(string.Concat(Enumerable.Repeat("<p>w</p>", count)), Ct);

        // Act
        var act = () => SelectorFilter.Exclude(document.Body!, [selector], Ct);

        // Assert
        if (tooLarge)
            act.Should().Throw<CrawlstoneException>().WithMessage("*too large for these selectors*");
        else
            act.Should().NotThrow();
    }

    [Fact]
    public void Given_Includes_Their_Matches_Are_All_The_Body_Keeps()
    {
        // Arrange
        var document = HtmlDom.Parse(Page, Ct);

        // Act
        var found = SelectorFilter.Include(document.Body!, ["section", "section p", "#a"], Ct);

        // Assert
        found.Should().BeTrue();
        document.Body!.InnerHtml.Should().StartWith("<div id=\"a\"");
        document.Body.TextContent.Should().Be("onetwothree");
    }

    [Fact]
    public void Given_An_Include_Without_A_Match_The_Body_Is_Empty()
    {
        // Arrange
        var document = HtmlDom.Parse(Page, Ct);

        // Act
        var found = SelectorFilter.Include(document.Body!, ["article"], Ct);

        // Assert
        found.Should().BeFalse();
        document.Body!.InnerHtml.Should().BeEmpty();
    }

    [Fact]
    public void Given_Excludes_Their_Matches_Are_Cut()
    {
        // Arrange
        var document = HtmlDom.Parse(Page, Ct);

        // Act
        SelectorFilter.Exclude(document.Body!, [".x", "section"], Ct);

        // Assert
        document.Body!.TextContent.Trim().Should().Be("four");
    }

    [Fact]
    public void Given_A_Match_Deep_Inside_Another_It_Is_Kept_Once_In_Its_Place()
    {
        // Arrange
        const string html = "<section><div><p>one</p></div><b>two</b></section><p>three</p>";
        var document = HtmlDom.Parse(html, Ct);

        // Act
        SelectorFilter.Include(document.Body!, ["p", "section"], Ct);

        // Assert
        document.Body!.InnerHtml.Should().Be(html);
    }
}
