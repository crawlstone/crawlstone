using System.Globalization;
using System.IO.Compression;
using System.Text;
using Crawlstone.Engine.Map.Sitemaps;

namespace Crawlstone.Engine.Tests.Map.Sitemaps;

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
        file.Pages.Select(page => page.Url).Should().Equal(new Uri("https://a.example/1?x=1&y=2"), new Uri("https://a.example/2"));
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
        file.Pages.Select(page => page.Url).Should().Equal(new Uri("https://a.example/1"));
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

    [Theory]
    [InlineData("<urlset><url><loc></loc></url><url><loc> </loc></url><url><loc>/1</loc></url></urlset>")]
    [InlineData("<feed><entry><link href=''/><link href='/1'/></entry></feed>")]
    public void Given_An_Empty_Address_It_Is_Not_That_Of_The_File_Itself(string content)
    {
        // Act
        var file = Parse(content);

        // Assert
        file.Pages.Select(page => page.Url).Should().Equal(new Uri("https://a.example/1"));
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
        file.Pages.Select(page => page.Url.AbsoluteUri).Should().Equal(urls);
    }

    [Theory]
    [InlineData("<url><loc>/1</loc><lastmod>{0}</lastmod></url>", "2026-11-02")]
    [InlineData("<url><lastmod> {0} </lastmod><loc>/1</loc></url>", "2026-11-02T01:00:00+01:00")]
    [InlineData("<url><loc>/1</loc><lastmod>{0}</lastmod></url>", "2026-11-02T00:00:00.000Z")]
    [InlineData("<url><loc>/1</loc><lastmod>{0}</lastmod></url>", "2026-11-02T00:00Z")]
    [InlineData("<item><link>/1</link><pubDate>{0}</pubDate></item>", "Mon, 02 Nov 2026 00:00:00 GMT")]
    [InlineData("<item><pubDate>{0}</pubDate><link>/1</link></item>", "Mon, 2 Nov 2026 01:00:00 +0100")]
    [InlineData("<entry><updated>{0}</updated><link href='/1'/></entry>", "2026-11-02T00:00:00Z")]
    public void Reads_The_Date_Of_A_Page_Before_Or_After_Its_Address(string entry, string date)
    {
        // Act
        var file = Parse($"<list>{string.Format(CultureInfo.InvariantCulture, entry, date)}</list>");

        // Assert
        file.Pages[0].LastModified.Should().Be(new DateTimeOffset(2026, 11, 2, 0, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void Given_A_Page_Without_A_Good_Date_It_Gets_None_Of_Another()
    {
        // Act
        var file = Parse(
            "<urlset><url><lastmod>2026</lastmod><loc>/1</loc></url><url><loc>/2</loc></url>"
            + "<url><loc>/3</loc><lastmod>soon</lastmod></url></urlset>");

        // Assert
        file.Pages.Select(page => page.LastModified?.Year).Should().Equal(2026, null, null);
    }

    [Theory]
    [InlineData("<urlset><url><loc>/1</loc></url></urlset>", true)]
    [InlineData("https://a.example/1", true)]
    [InlineData("<urlset><url><loc>/1</loc></url>", false)]
    [InlineData("<urlset><url><loc>/1</loc></url></oops>", false)]
    public void Tells_Whether_A_File_Was_Read_To_Its_End(string content, bool expected)
    {
        // Act
        var file = Parse(content);

        // Assert
        file.IsWhole.Should().Be(expected);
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
        file.Pages.Select(page => page.Url).Should().Equal(new Uri("https://a.example/1"));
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
        file.IsWhole.Should().BeFalse();
        file.Pages.Should().HaveCountGreaterThan(10_000);
        file.Pages.Sum(page => page.Url.AbsoluteUri.Length).Should().BeLessThan(26_000_000);
    }

    [Fact]
    public void Given_A_Text_Past_The_Limit_The_Address_It_Cuts_Off_Is_Left_Out()
    {
        // Arrange
        const string whole = "https://a.example/1\n";
        var lines = $"{whole}{new string(' ', 5_000_000 - whole.Length - 20)}\nhttps://a.example/{new string('x', 50)}\n";

        // Act
        var file = Parse(lines);

        // Assert
        file.IsWhole.Should().BeFalse();
        file.Pages.Select(page => page.Url).Should().Equal(new Uri("https://a.example/1"));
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
