using Crawlstone.Engine.Content.Dom;
using Crawlstone.Engine.Content.Metadata;
using Crawlstone.Engine.Content.Pipeline;
using Crawlstone.Engine.Content.Results;

namespace Crawlstone.Engine.Tests.Content.Metadata;

public class LinkReaderTests : UnitTestBase
{
    private const string Page = """
        <a href="https://example.test/a#top">Alpha&#8203; &#8207;one</a><a href="https://example.test/a#end">again</a>
        <a href="mailto:a@example.test">mail</a><a href="https://example.test/i"><img src="https://example.test/i.png"
        alt="Logo"></a><img src="data:image/png;base64,AA==">
        """;

    private readonly PageBudget _budget = new(Ct);

    [Fact]
    public void Given_Links_Each_Address_Is_Listed_Once_Without_Direction_Marks()
    {
        // Act
        var links = LinkReader.Links(HtmlDom.Parse(Page, Ct), _budget);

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
        var images = LinkReader.Images(HtmlDom.Parse(Page, Ct), _budget);

        // Assert
        images.Should().Equal(new PageImage("https://example.test/i.png", "Logo"));
    }

    [Theory]
    [InlineData("<a href='https://example.test/{0}'></a>")]
    [InlineData("<img src='https://example.test/{0}'>")]
    public void Given_More_Links_Or_Images_Than_Are_Listed_A_Warning_Says_So(string element)
    {
        // Arrange
        var numbers = Enumerable.Range(0, LinkReader.MaxLinks + 1);
        var document = HtmlDom.Parse(string.Concat(numbers.Select(number => string.Format(element, number))), Ct);

        // Act
        var links = LinkReader.Links(document, _budget);
        var images = LinkReader.Images(document, _budget);

        // Assert
        (links.Count + images.Count).Should().Be(LinkReader.MaxLinks);
        _budget.Warnings.Should().ContainSingle();
    }
}
