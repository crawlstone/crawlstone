using Crawlstone.Engine.Content.Dom;
using Crawlstone.Engine.Content.Pipeline;

namespace Crawlstone.Engine.Tests.Content.Dom;

public class UrlResolverTests : UnitTestBase
{
    private static readonly Uri Page = new("https://docs.example.test/guide/page?v=2");

    [Theory]
    [InlineData("/x", "https://docs.example.test/x")]
    [InlineData("//cdn.example.test/y", "https://cdn.example.test/y")]
    [InlineData("z", "https://docs.example.test/guide/z")]
    [InlineData("#part", "https://docs.example.test/guide/page?v=2#part")]
    [InlineData("mailto:a@example.test", "mailto:a@example.test")]
    public void Given_A_Reference_It_Is_Made_Absolute(string reference, string expected)
    {
        // Act
        var resolved = UrlResolver.Resolve(Page, reference);

        // Assert
        resolved!.AbsoluteUri.Should().Be(expected);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData(" JavaScript:void(0)")]
    [InlineData("java\nscript:alert(1)")]
    [InlineData("vbscript:x")]
    public void Given_A_Script_Target_There_Is_No_Address(string reference)
    {
        // Act
        var resolved = UrlResolver.Resolve(Page, reference);

        // Assert
        resolved.Should().BeNull();
    }

    [Theory]
    [InlineData("<base href=\"/other/\">", "https://docs.example.test/other/a")]
    [InlineData("<base href=\"//cdn.example.test/\">", "https://cdn.example.test/a")]
    [InlineData("<base href=\"sub/\">", "https://docs.example.test/guide/sub/a")]
    [InlineData("<base href=\"javascript:x\">", "https://docs.example.test/guide/a")]
    [InlineData("", "https://docs.example.test/guide/a")]
    public void Given_A_Base_Element_Links_Resolve_Against_It(string head, string expected)
    {
        // Arrange
        var document = HtmlDom.Parse(head + "<a href=\"a\">x</a>", Ct);

        // Act
        UrlResolver.Absolutize(document, UrlResolver.BaseOf(document, Page), new PageBudget(Ct));

        // Assert
        document.QuerySelector("a")!.GetAttribute("href").Should().Be(expected);
    }

    [Theory]
    [InlineData("/x?a=1", "/x?a=1")]
    [InlineData("z", "z")]
    [InlineData("//cdn.example.test/y", "//cdn.example.test/y")]
    [InlineData("https://docs.example.test", "https://docs.example.test/")]
    [InlineData("javascript:alert(1)", null)]
    public void Given_A_File_Without_An_Address_Relative_Links_Stay_As_Written(string reference, string? expected)
    {
        // Arrange
        var file = new Uri("file:///upload");
        var document = HtmlDom.Parse($"<a href=\"{reference}\">x</a>", Ct);

        // Act
        UrlResolver.Absolutize(document, UrlResolver.BaseOf(document, file), new PageBudget(Ct));

        // Assert
        document.QuerySelector("a")!.GetAttribute("href").Should().Be(expected);
    }

    [Fact]
    public void Given_A_Base_Past_The_Limit_The_Page_Itself_Is_The_Base()
    {
        // Arrange
        var path = new string('b', PageBudget.MaxAddress);
        var document = HtmlDom.Parse($"<base href=\"/{path}/\"><a href=\"a\">x</a>", Ct);

        // Act
        var url = UrlResolver.BaseOf(document, Page);

        // Assert
        url.Should().Be(Page);
    }

    [Fact]
    public void Given_An_Address_Past_The_Limit_The_Link_Loses_Its_Target()
    {
        // Arrange
        var path = new string('a', PageBudget.MaxAddress);
        var document = HtmlDom.Parse($"<a href=\"{path}\">x</a><img srcset=\"{path} 1x, b 2x\">", Ct);
        var budget = new PageBudget(Ct);

        // Act
        UrlResolver.Absolutize(document, Page, budget);

        // Assert
        document.Body!.InnerHtml.Should().Be("<a>x</a><img srcset=\"https://docs.example.test/guide/b 2x\">");
        budget.Warnings.Should().ContainSingle();
    }

    [Fact]
    public void Given_A_Source_Set_With_Commas_In_Its_Addresses_Each_Stays_Whole()
    {
        // Act
        var candidates = SourceSet.Parse("/w_1,h_2/a.png 1x, /w_3,h_4/a.png 2x").ToList();

        // Assert
        candidates.Should().Equal(
            new SourceCandidate("/w_1,h_2/a.png", "1x"),
            new SourceCandidate("/w_3,h_4/a.png", "2x"));
    }
}
