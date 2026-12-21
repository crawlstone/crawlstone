using Flint.Features.Content.Dom;

namespace Flint.Tests.Features.Content.Dom;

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
        UrlResolver.Absolutize(document, UrlResolver.BaseOf(document, Page), Ct);

        // Assert
        document.QuerySelector("a")!.GetAttribute("href").Should().Be(expected);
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
