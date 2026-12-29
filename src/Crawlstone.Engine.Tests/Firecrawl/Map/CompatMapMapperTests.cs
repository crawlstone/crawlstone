using System.Text.Json;
using Crawlstone.Engine.Firecrawl.Map;
using Crawlstone.Engine.Firecrawl.Requests;
using Crawlstone.Engine.Map.Requests;

namespace Crawlstone.Engine.Tests.Firecrawl.Map;

public class CompatMapMapperTests
{
    [Fact]
    public void Given_No_Options_The_Map_Has_The_Defaults_Of_Firecrawl()
    {
        // Act
        var (request, warnings) = MapOf("""{ "url": "shop.example", "origin": "js-sdk@1", "redactPII": false }""");

        // Assert
        request.Limit.Should().Be(5_000);
        request.Search.Should().BeNull();
        request.Sitemap.Should().Be(SitemapMode.Include);
        request.UseCache.Should().BeTrue();
        request.IncludeSubdomains.Should().BeTrue();
        request.IgnoreQueryParameters.Should().BeTrue();
        warnings.Should().BeEmpty();
    }

    [Fact]
    public void Given_Every_Option_Each_Reaches_The_Map()
    {
        // Act
        var (request, _) = MapOf(
            """
            {
              "url": "https://shop.example", "search": "preis", "sitemap": "only", "includeSubdomains": false,
              "ignoreQueryParameters": false, "ignoreCache": true, "limit": 7, "timeout": 9000
            }
            """);

        // Assert
        request.Limit.Should().Be(7);
        request.Search.Should().Be("preis");
        request.Sitemap.Should().Be(SitemapMode.Only);
        request.UseCache.Should().BeFalse();
        request.TimeoutMs.Should().Be(9_000);
        request.IncludeSubdomains.Should().BeFalse();
        request.IgnoreQueryParameters.Should().BeFalse();
    }

    [Theory]
    [InlineData("""{ "url": "a.test", "location": { "country": "AT" } }""", "`location`")]
    [InlineData("""{ "url": "a.test", "maxDiscoveryDepth": 2 }""", "`maxDiscoveryDepth`")]
    [InlineData("""{ "url": "a.test", "includePaths": [] }""", "`includePaths`")]
    [InlineData("""{ "url": "a.test", "prompt": "only the blog" }""", "`prompt`")]
    [InlineData("""{ "url": "a.test", "redactPII": true }""", "`redactPII`")]
    [InlineData("""{ "url": "a.test", "threatProtection": { "mode": "normal" } }""", "`threatProtection`")]
    [InlineData("""{ "url": "a.test", "somethingNew": 1 }""", "`somethingNew`")]
    [InlineData("""{ "url": "a.test", "deduplicateSimilarURLs": true }""", "`deduplicateSimilarURLs`")]
    [InlineData("""{ "url": "a.test", "ignoreSitemap": true }""", "`ignoreSitemap`")]
    [InlineData("""{ "url": "a.test", "Authorization: Bearer x": 1 }""", "`Authorization…`")]
    [InlineData("""{ "url": "a.test", "timeout": 600000 }""", "`timeout`")]
    public void Given_An_Option_That_Does_Nothing_Here_The_Answer_Warns(string body, string named)
    {
        // Act
        var (_, warnings) = MapOf(body);

        // Assert
        warnings.Should().ContainSingle();
        warnings[0].Should().Contain(named);
    }

    private static MappedMap MapOf(string body)
    {
        var json = JsonDocument.Parse(body).RootElement;

        return CompatMapMapper.Of(CompatJson.Read<CompatMapRequest>(json, path: ""));
    }
}
