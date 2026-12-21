using Flint.Features.Content;
using Flint.Features.Content.Dom;
using Flint.Features.Content.Reading;

namespace Flint.Tests.Features.Content.Reading;

public class LinkReaderTests : UnitTestBase
{
    private const string Page = """
        <a href="https://example.test/a#top">Alpha&#8203; &#8207;one</a><a href="https://example.test/a#end">again</a>
        <a href="mailto:a@example.test">mail</a><a href="https://example.test/i"><img src="https://example.test/i.png"
        alt="Logo"></a><img src="data:image/png;base64,AA==">
        """;

    [Fact]
    public void Given_Links_Each_Address_Is_Listed_Once_Without_Direction_Marks()
    {
        // Act
        var links = LinkReader.Links(HtmlDom.Parse(Page, Ct), Ct);

        // Assert
        links.Should().HaveCount(4);
        links[0].Should().Be(new PageLink("https://example.test/a#top", "Alpha one"));
        links[3].Text.Should().Be("Logo");
    }

    [Fact]
    public void Given_Links_A_Crawl_Gets_Web_Pages_Without_Fragments()
    {
        // Act
        var discovered = LinkReader.Discovered(HtmlDom.Parse(Page, Ct), Ct);

        // Assert
        discovered.Should().Equal(new Uri("https://example.test/a"), new Uri("https://example.test/i"));
    }

    [Fact]
    public void Given_Images_Data_Addresses_Are_Left_Out()
    {
        // Act
        var images = LinkReader.Images(HtmlDom.Parse(Page, Ct), Ct);

        // Assert
        images.Should().Equal(new PageImage("https://example.test/i.png", "Logo"));
    }
}
