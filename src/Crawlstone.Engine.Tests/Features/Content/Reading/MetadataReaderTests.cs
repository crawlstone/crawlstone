using Crawlstone.Engine.Features.Content.Dom;
using Crawlstone.Engine.Features.Content.Reading;

namespace Crawlstone.Engine.Tests.Features.Content.Reading;

public class MetadataReaderTests : UnitTestBase
{
    private const string Page = """
        <html lang="de"><head><title>  Pumps
        for wells </title>
        <meta name="description" content="Caf&amp;eacute; &amp; more">
        <meta property="og:title" content="Pumps"><meta name="twitter:card" content="summary">
        <meta name="tag" content="a"><meta name="tag" content="b">
        <link rel="canonical" href="https://example.test/pumps"><link rel="shortcut icon" href="https://example.test/i.ico">
        <script type="application/ld+json">{"@type":"Article","datePublished":"2026-01-02","author":{"name":"Ada"}}</script>
        <script type="application/ld+json">{broken</script>
        </head><body><svg><title>icon</title></svg></body></html>
        """;

    [Fact]
    public void Given_A_Page_Its_Head_Is_Read()
    {
        // Act
        var metadata = MetadataReader.Read(HtmlDom.Parse(Page, Ct), new Dictionary<string, string>());

        // Assert
        metadata.Title.Should().Be("Pumps for wells");
        metadata.Description.Should().Be("Caf&eacute; & more");
        metadata.Language.Should().Be("de");
        metadata.CanonicalUrl.Should().Be("https://example.test/pumps");
        metadata.Favicon.Should().Be("https://example.test/i.ico");
        metadata.OpenGraph.Should().ContainKey("og:title");
        metadata.Twitter.Should().ContainKey("twitter:card");
        metadata.Meta["tag"].Should().Equal("a", "b");
    }

    [Fact]
    public void Given_Json_Ld_Its_Objects_Fill_The_Author_And_The_Date()
    {
        // Act
        var metadata = MetadataReader.Read(HtmlDom.Parse(Page, Ct), new Dictionary<string, string>());

        // Assert
        metadata.JsonLd.Should().ContainSingle();
        metadata.Author.Should().Be("Ada");
        metadata.PublishedAt.Should().Be("2026-01-02");
    }

    [Fact]
    public void Given_Json_Ld_With_A_Null_Character_The_Object_Is_Kept_Without_It()
    {
        // Arrange
        const string script = """<script type="application/ld+json">{"name":"We\u0000ll"}</script>""";

        // Act
        var metadata = MetadataReader.Read(HtmlDom.Parse(script, Ct), new Dictionary<string, string>());
        var written = metadata.JsonLd[0].GetRawText();

        // Assert
        written.Should().Be("""{"name":"Well"}""");
    }

    [Fact]
    public void Given_No_Title_The_First_Heading_Is_The_Title()
    {
        // Act
        var metadata = MetadataReader.Read(HtmlDom.Parse("<h1>Wells</h1>", Ct), new Dictionary<string, string>());

        // Assert
        metadata.Title.Should().Be("Wells");
    }

    [Fact]
    public void Given_A_Meta_Name_As_Long_As_A_Page_It_Is_Left_Out()
    {
        // Arrange
        var document = HtmlDom.Parse($"<meta name={new string('n', 1_000)} content=a>", Ct);

        // Act
        var metadata = MetadataReader.Read(document, new Dictionary<string, string>());

        // Assert
        metadata.Meta.Should().BeEmpty();
    }
}
