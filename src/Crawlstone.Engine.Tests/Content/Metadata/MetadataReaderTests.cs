using System.Text.Json;
using Crawlstone.Engine.Content.Dom;
using Crawlstone.Engine.Content.Metadata;
using Crawlstone.Engine.Content.Results;

namespace Crawlstone.Engine.Tests.Content.Metadata;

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
        var metadata = MetadataReader.Read(HtmlDom.Parse(Page, Ct), new Dictionary<string, string>(), Ct);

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
        var metadata = MetadataReader.Read(HtmlDom.Parse(Page, Ct), new Dictionary<string, string>(), Ct);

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
        var metadata = MetadataReader.Read(HtmlDom.Parse(script, Ct), new Dictionary<string, string>(), Ct);
        var written = metadata.JsonLd[0].GetRawText();

        // Assert
        written.Should().Be("""{"name":"Well"}""");
    }

    // Threads of comments nest like this, and what can't be read back would take the whole list of pages with it
    [Theory]
    [InlineData(20, 1)]
    [InlineData(30, 0)]
    public void Given_Json_Ld_Nested_Deeper_Than_Json_Is_Read_It_Is_Left_Out(int replies, int kept)
    {
        // Arrange
        var thread = string.Concat(Enumerable.Repeat("{\"comment\":[", replies))
            + "{}"
            + string.Concat(Enumerable.Repeat("]}", replies));
        var document = HtmlDom.Parse($"<script type='application/ld+json'>{thread}</script>", Ct);

        // Act
        var metadata = MetadataReader.Read(document, new Dictionary<string, string>(), Ct);
        var pages = new { Items = new[] { new { Content = new { Metadata = metadata } } } };
        var act = () => JsonSerializer.Serialize(pages);

        // Assert
        act.Should().NotThrow();
        metadata.JsonLd.Should().HaveCount(kept);
    }

    [Fact]
    public void Given_No_Title_The_First_Heading_Is_The_Title()
    {
        // Act
        var metadata = MetadataReader.Read(
            HtmlDom.Parse("<h1>Wells</h1>", Ct), new Dictionary<string, string>(), Ct);

        // Assert
        metadata.Title.Should().Be("Wells");
    }

    [Fact]
    public void Given_A_Meta_Name_As_Long_As_A_Page_It_Is_Left_Out()
    {
        // Arrange
        var document = HtmlDom.Parse($"<meta name={new string('n', 1_000)} content=a>", Ct);

        // Act
        var metadata = MetadataReader.Read(document, new Dictionary<string, string>(), Ct);

        // Assert
        metadata.Meta.Should().BeEmpty();
    }

    [Fact]
    public void Given_Headings_Each_Is_Read_With_Its_Level_And_Bounds()
    {
        // Arrange
        var html = "<h1>Our <b>wells</b>\n and pumps</h1><nav><h3>Menu</h3></nav><h2> </h2>"
            + $"<h2>{new string('a', 2_000)}</h2>"
            + string.Concat(Enumerable.Repeat("<h6>x</h6>", 600));

        // Act
        var metadata = MetadataReader.Read(HtmlDom.Parse(html, Ct), new Dictionary<string, string>(), Ct);

        // Assert
        metadata.Headings.Should().HaveCount(500);
        metadata.Headings[0].Should().Be(new PageHeading(1, "Our wells and pumps"));
        metadata.Headings[1].Should().Be(new PageHeading(3, "Menu"));
        metadata.Headings[2].Text.Should().HaveLength(1_000);
    }

    [Fact]
    public void Given_Other_Versions_Of_The_Page_Each_Is_Named()
    {
        // Arrange
        const string head =
            """
            <link rel="alternate" hreflang="en" href="https://example.test/en">
            <link rel="alternate" type="application/rss+xml" title="News" href="https://example.test/feed">
            <link rel="alternate stylesheet" href="https://example.test/dark.css">
            <meta property="og:locale:alternate" content="de_AT"><meta property="og:locale:alternate" content="fr_FR">
            """;

        // Act
        var metadata = MetadataReader.Read(HtmlDom.Parse(head, Ct), new Dictionary<string, string>(), Ct);

        // Assert
        metadata.AlternateLocales.Should().Equal("de_AT", "fr_FR");
        metadata.Alternates.Should().Equal(
            new AlternateLink("https://example.test/en", "en", null, null),
            new AlternateLink("https://example.test/feed", null, "application/rss+xml", "News")
        );
    }
}
