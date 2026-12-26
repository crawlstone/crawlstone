using System.IO.Compression;
using System.Text;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Map.Requests;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Tests.Jobs.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Tests.Jobs.Crawls;

// Against real answers, so the fetcher, robots.txt, the readers and the crawl have to fit together
public class CrawlSiteTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Site_Of_300_Pages_With_A_Calendar_Every_Page_Is_Scraped_Once()
    {
        // Arrange
        var host = Fixture.Site.NewHost();
        host.Answer("/", Links("/1", "/calendar/1", "/closed"));
        host.Answer("/closed", SiteAnswers.Html("<p>Private"));
        host.Robots("User-agent: *\nDisallow: /closed");

        foreach (var number in Enumerable.Range(1, 298))
        {
            host.Answer($"/{number}", Links($"/{number * 2}", $"/{(number * 2) + 1}", "/", $"/{number}?sort=asc"));
            host.Answer($"/calendar/{number}", Links($"/calendar/{number + 1}", $"/calendar/{number - 1}"));
        }

        var request = Crawl(host.Url("/").AbsoluteUri) with
        {
            ExcludePaths = ["^/calendar/[0-9]{2,}"],
            Concurrency = 20
        };

        // Act
        var id = await StartAsync(request);
        var job = await WaitForEndAsync(id);
        var ends = await EndsOfAsync(id);
        var visits = host.Paths.Where(path => path != "/robots.txt").ToList();

        // Assert
        job.Status.Should().Be(JobStatus.Completed);
        job.Failed.Should().Be(0);
        job.Total.Should().Be(job.Completed);
        ends.Should().ContainSingle();
        visits.Should().OnlyHaveUniqueItems();
        visits.Should().Contain("/298");
        visits.Should().Contain("/calendar/9");
        visits.Should().NotContain("/closed");
        visits.Should().NotContain("/calendar/10");
    }

    [Theory]
    [InlineData(SitemapMode.Include, new[] { "/", "/linked", "/packed", "/listed" })]
    [InlineData(SitemapMode.Only, new[] { "/", "/packed", "/listed" })]
    [InlineData(SitemapMode.Skip, new[] { "/", "/linked" })]
    public async Task Given_Sitemaps_Named_By_Robots_The_Mode_Decides_About_Their_Pages(
        SitemapMode mode, string[] expected)
    {
        // Arrange
        var host = Fixture.Site.NewHost();
        host.Robots($"Sitemap: {host.Url("/maps/index.xml")}");
        host.Answer("/", Links("/linked"));
        host.Answer("/linked", Links("/linked"));
        host.Answer("/packed", SiteAnswers.Html("<p>Zirbe"));
        host.Answer("/listed", SiteAnswers.Html("<p>Lärche"));
        host.Answer("/maps/list.txt", SiteAnswers.Text($"{host.Url("/listed")}\nhttps://other.example/a"));
        host.Answer("/maps/packed.xml.gz", SiteAnswers.Bytes(
            Pack($"<urlset><url><loc>{host.Url("/packed")}</loc></url></urlset>"), "application/x-gzip"));
        host.Answer("/maps/index.xml", SiteAnswers.Text(
            "<sitemapindex><sitemap><loc>packed.xml.gz</loc></sitemap><sitemap><loc>list.txt</loc></sitemap>"
            + "<sitemap><loc>index.xml</loc></sitemap><sitemap><loc>missing.xml</loc></sitemap></sitemapindex>",
            "application/xml"));

        // Act
        var id = await StartAsync(Crawl(host.Url("/").AbsoluteUri) with { Sitemap = mode });
        await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Assert
        pages.Select(page => page.Url.AbsolutePath).Should().BeEquivalentTo(expected);
        pages.Should().OnlyContain(page => page.State == JobPageState.Completed);
    }

    [Fact]
    public async Task Given_A_Sitemap_On_Another_Host_It_Gets_None_Of_The_Callers_Headers()
    {
        // Arrange
        var other = Fixture.Site.NewHost().Answer("/map.txt", SiteAnswers.Text(""));
        var host = Fixture.Site.NewHost().Robots($"Sitemap: {other.Url("/map.txt")}");
        host.Answer("/", SiteAnswers.Html("<p>Zirbe"));
        host.Answer("/sitemap.xml", SiteAnswers.Text(""));
        var headers = new Dictionary<string, string>
        {
            ["Authorization"] = Job.Secret
        };

        var request = Crawl(host.Url("/").AbsoluteUri) with
        {
            Sitemap = SitemapMode.Include,
            Scrape = new ScrapeOptions
            {
                Request = new RequestOptions { Headers = headers }
            }
        };

        // Act
        await WaitForEndAsync(await StartAsync(request));

        // Assert
        other.Paths.Should().Equal("/robots.txt", "/map.txt");
        other.Requests.Should().OnlyContain(sent => sent.Header("Authorization") == null);
        host.Requests.Single(sent => sent.Path == "/").Header("Authorization").Should().Be(Job.Secret);
        host.Requests.Single(sent => sent.Path == "/sitemap.xml").Header("Authorization").Should().Be(Job.Secret);
    }

    [Fact]
    public async Task Given_A_Start_That_Fails_The_Sitemap_Keeps_The_Crawl_Going()
    {
        // Arrange
        var host = Fixture.Site.NewHost();
        host.Answer("/", SiteAnswers.Reset());
        host.Answer("/a", SiteAnswers.Html("<p>Zirbe"));
        host.Answer("/sitemap.xml", SiteAnswers.Text("<urlset><url><loc>/a</loc></url></urlset>", "text/xml"));

        // Act
        var id = await StartAsync(Crawl(host.Url("/").AbsoluteUri) with { Sitemap = SitemapMode.Include });
        var job = await WaitForEndAsync(id);

        // Assert
        job.Failed.Should().Be(1);
        job.Completed.Should().Be(1);
        job.Status.Should().Be(JobStatus.Completed);
    }

    [Fact]
    public async Task Given_Redirects_To_One_Page_It_Is_Kept_Once()
    {
        // Arrange
        var host = Fixture.Site.NewHost();
        host.Answer("/", Links("/old", "/older"));
        host.Answer("/old", SiteAnswers.Redirect("/new"));
        host.Answer("/older", SiteAnswers.Redirect("/new"));
        host.Answer("/new", Links("/new/child"));
        host.Answer("/new/child", SiteAnswers.Html("<p>Zirbe"));

        // Act
        var id = await StartAsync(Crawl(host.Url("/").AbsoluteUri) with { Concurrency = 1 });
        var job = await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Assert
        job.Completed.Should().Be(3);
        pages.Count(page => page.State is JobPageState.Skipped).Should().Be(1);
        pages.Select(page => page.Url.AbsolutePath).Should().Equal("/", "/old", "/older", "/new/child");
    }

    private static RequestDelegate Links(params IEnumerable<string> targets)
    {
        var links = targets.Select(target => $"<li><a href=\"{target}\">Seite</a></li>");

        return SiteAnswers.Html($"<nav><ul>{string.Concat(links)}</ul></nav><main><p>Zirbenholz</p></main>");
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
}
