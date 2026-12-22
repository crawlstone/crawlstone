using System.Globalization;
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

    private const long Megabyte = 1024 * 1024;

    // Enough to see it grow, and little enough to do no harm if it does
    private const int GrowingCharacters = 5_000_000;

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

    // The reader gets a file in pieces, and an address can lie across two of them
    [Fact]
    public void Given_A_Long_File_Every_Address_Is_Whole()
    {
        // Arrange
        var query = string.Concat(Enumerable.Repeat("&filter=naturholz", 20));
        var urls = Enumerable
            .Range(1, 5_000)
            .Select(number => $"https://a.example/{number}?page={number}{query}")
            .ToList();

        var entries = urls.Select(url => $"<url><loc>{url.Replace("&", "&amp;")}</loc></url>");

        // Act
        var file = Parse($"<urlset>{string.Concat(entries)}</urlset>");

        // Assert
        file.Pages.Select(page => page.AbsoluteUri).Should().Equal(urls);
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

    [Theory]
    [InlineData("<urlset>", "<a>")]
    [InlineData("<urlset", " a=''")]
    [InlineData("<urlset", " a#=''")]
    [InlineData("<urlset>", "<a#/>")]
    [InlineData("<urlset>", "<a xmlns='#'/>")]
    [InlineData("<urlset><url><loc>", "a<!---->")]
    public void Given_A_Small_Packed_File_That_Grows_Without_End_It_Takes_Little_Memory(string start, string part)
    {
        // Arrange
        var body = Pack(start, part, GrowingCharacters);

        // Act
        var before = GC.GetAllocatedBytesForCurrentThread();
        var file = SitemapParser.Parse(body, Address);
        var taken = GC.GetAllocatedBytesForCurrentThread() - before;

        // Assert
        file.Pages.Should().BeEmpty();
        taken.Should().BeLessThan(35 * Megabyte);
    }

    [Fact]
    public void Given_A_Place_That_Grows_Without_End_What_Came_Before_It_Counts()
    {
        // Act
        var file = SitemapParser.Parse(
            Pack("<urlset><url><loc>/1</loc></url>", "<a>", GrowingCharacters), Address);

        // Assert
        file.Pages.Should().Equal(new Uri("https://a.example/1"));
    }

    [Fact]
    public void Given_Many_Pages_Relative_To_A_Long_Address_It_Takes_Only_Some_Of_Them()
    {
        // Arrange
        var address = new Uri($"https://a.example/{new string('p', 2_000)}/sitemap.xml");
        var body = Pack("<urlset>", "<url><loc>1</loc></url>", characters: 700_000);

        // Act
        var file = SitemapParser.Parse(body, address);

        // Assert
        file.Pages.Should().HaveCountGreaterThan(10_000);
        file.Pages.Sum(page => page.AbsoluteUri.Length).Should().BeLessThan(26_000_000);
    }

    private static byte[] Pack(string content) => Pack(content, "", 0);

    // The part again and again, with a number of its own in place of a `#`
    private static byte[] Pack(string start, string part, int characters)
    {
        using var target = new MemoryStream();
        using (var gzip = new GZipStream(target, CompressionLevel.Optimal, leaveOpen: true))
        using (var writer = new StreamWriter(gzip))
        {
            writer.Write(start);

            for (var length = 0; length < characters; length += part.Length)
            {
                writer.Write(part.Replace("#", length.ToString("x", CultureInfo.InvariantCulture)));
            }
        }

        return target.ToArray();
    }

    private static SitemapFile Parse(string content) => SitemapParser.Parse(Encoding.UTF8.GetBytes(content), Address);
}
