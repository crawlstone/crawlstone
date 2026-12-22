using System.IO.Compression;
using System.Text;
using Flint.Features.Jobs.Crawling.Sitemaps;

namespace Flint.Tests.Features.Jobs.Crawling.Sitemaps;

public class SitemapParserTests : UnitTestBase
{
    private const string UrlSet =
        """
        <?xml version="1.0" encoding="UTF-8"?>
        <urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9" xmlns:image="http://www.google.com/schemas/sitemap-image/1.1">
          <url><loc> https://a.example/1?x=1&amp;y=2 </loc><image:image><image:loc>https://a.example/i</image:loc></image:image></url>
          <url><lastmod>2026-11-02</lastmod><loc><![CDATA[https://a.example/2]]></loc></url>
        </urlset>
        """;

    private static readonly Uri Address = new("https://a.example/sitemap.xml");

    [Fact]
    public void Reads_The_Pages_Of_A_Url_Set()
    {
        // Act
        var file = Parse(UrlSet);

        // Assert
        file.Files.Should().BeEmpty();
        file.Pages.Should().Equal(new Uri("https://a.example/1?x=1&y=2"), new Uri("https://a.example/2"));
    }

    [Fact]
    public void Reads_The_Files_Of_An_Index()
    {
        // Act
        var file = Parse("<sitemapindex><sitemap><loc>/posts.xml.gz</loc></sitemap></sitemapindex>");

        // Assert
        file.Pages.Should().BeEmpty();
        file.Files.Should().Equal(new Uri("https://a.example/posts.xml.gz"));
    }

    [Theory]
    [InlineData("<rss><channel><link>https://a.example/</link><item><link>https://a.example/1</link></item></channel></rss>")]
    [InlineData("<feed><link href='/feed'/><entry><link rel='edit' href='/e'/><link href='/1'/></entry></feed>")]
    [InlineData("https://a.example/1\n\nnothing\n")]
    [InlineData("\n\n  <?xml version='1.0'?><urlset><url><loc>/1</loc></url></urlset>")]
    [InlineData("<urlset><url><loc>/1</loc></url><url><loc>/2")]
    public void Reads_Feeds_Texts_And_What_Is_Not_Quite_Right(string content)
    {
        // Act
        var file = Parse(content);

        // Assert
        file.Pages.Should().Equal(new Uri("https://a.example/1"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("<!DOCTYPE html><html><body>Not found</body></html>")]
    [InlineData("<!DOCTYPE u [<!ENTITY x SYSTEM 'file:///etc/passwd'>]><urlset><url><loc>&x;</loc></url></urlset>")]
    public void Given_No_Sitemap_It_Finds_Nothing(string content)
    {
        // Act
        var file = Parse(content);

        // Assert
        file.Pages.Should().BeEmpty();
        file.Files.Should().BeEmpty();
    }

    [Fact]
    public void Reads_A_Packed_File()
    {
        // Act
        var file = SitemapParser.Parse(Pack(UrlSet), Address);

        // Assert
        file.Pages.Should().HaveCount(2);
    }

    [Fact]
    public void Given_A_Packed_File_That_Is_Cut_Off_It_Does_Not_Fail()
    {
        // Act
        var read = () => SitemapParser.Parse(Pack(UrlSet)[..^30], Address);

        // Assert
        read.Should().NotThrow();
    }

    private static byte[] Pack(string content)
    {
        using var target = new MemoryStream();
        using (var gzip = new GZipStream(target, CompressionLevel.Optimal, leaveOpen: true))
        {
            gzip.Write(Encoding.UTF8.GetBytes(content));
        }

        return target.ToArray();
    }

    private static SitemapFile Parse(string content) => SitemapParser.Parse(Encoding.UTF8.GetBytes(content), Address);
}
