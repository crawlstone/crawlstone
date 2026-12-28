using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Map.Requests;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Infrastructure.Security.Egress.Support;
using Crawlstone.Engine.Tests.Jobs.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Security;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Egress;

// What a job is told to fetch, by its caller and by the site
public class CrawlEgressTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    private const string Blocked = "blocked_address";

    private TestSite Site => Fixture.Site;

    [Fact]
    public async Task Given_A_Site_That_Names_Sitemaps_Inside_The_Network_They_Are_Passed_Over()
    {
        // Arrange
        var host = Site.NewHost();
        var named = Site.AllInside("robots");
        var children = Site.AllInside("index");
        host.Robots(RobotsNaming(named.Append(host.Url("/index"))));
        host.Answer("/", SiteAnswers.Html("<p>Zirbe"));
        host.Answer("/index", SiteAnswers.Text(IndexOf(children.Append(host.Url("/last"))), "application/xml"));
        host.Answer("/last", SiteAnswers.Text($"{host.Url("/listed")}"));

        // Act
        await WaitForEndAsync(await StartAsync(Everywhere(host)));

        // Assert
        Site.Reached("robots").Should().BeEmpty();
        Site.Reached("index").Should().BeEmpty();
        host.Paths.Should().Contain("/listed");
        await ShouldRefuseAsync([.. named, .. children]);
    }

    [Fact]
    public async Task Given_Sitemaps_That_Redirect_Inside_The_Network_They_Are_Passed_Over()
    {
        // Arrange
        var host = Site.NewHost();
        var files = host.RedirectingTo(Site.AllInside("map"), "to-map");
        host.Robots(RobotsNaming(files.Append(host.Url("/last"))));
        host.Answer("/", SiteAnswers.Html("<p>Zirbe"));
        host.Answer("/last", SiteAnswers.Text($"{host.Url("/listed")}"));

        // Act
        await WaitForEndAsync(await StartAsync(Everywhere(host)));

        // Assert
        Site.Reached("map").Should().BeEmpty();
        host.Paths.Should().Contain("/listed");
        host.PathsIn("to-map").Should().HaveCount(files.Count);
        await ShouldRefuseAsync(files);
    }

    [Fact]
    public async Task Given_Pages_Inside_The_Network_Listed_And_Linked_They_Fail_And_Are_Not_Reached()
    {
        // Arrange
        var host = Site.NewHost();
        var links = Site.AllInside("linked").Select(url => $"<a href=\"{url}\">Seite</a>");
        host.Answer("/", SiteAnswers.Html($"<main>{string.Concat(links)}</main>"));
        host.Answer("/sitemap.xml", SiteAnswers.Text(string.Join('\n', Site.AllInside("listed"))));

        // Act
        var id = await StartAsync(Everywhere(host));
        await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);
        var inside = pages.Where(page => page.Url.Host != host.Name).ToList();

        // Assert
        Site.Reached("linked").Should().BeEmpty();
        Site.Reached("listed").Should().BeEmpty();
        inside.Should().Contain(page => page.Url.AbsolutePath.StartsWith("/inside/linked/"));
        inside.Should().Contain(page => page.Url.AbsolutePath.StartsWith("/inside/listed/"));
        inside.Should().OnlyContain(page => page.ErrorCode == Blocked);
    }

    [Fact]
    public async Task Given_Pages_That_Redirect_Inside_The_Network_They_Fail_And_Nothing_Is_Reached()
    {
        // Arrange
        var host = Site.NewHost();
        var listed = host.RedirectingTo(Site.AllInside("page"));
        host.Answer("/", SiteAnswers.Html("<p>Zirbe"));
        host.Answer("/sitemap.xml", SiteAnswers.Text(string.Join('\n', listed)));

        // Act
        var id = await StartAsync(Everywhere(host));
        await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Assert
        Site.Reached("page").Should().BeEmpty();
        pages.Skip(1).Should().HaveCount(listed.Count);
        pages.Skip(1).Should().OnlyContain(page => page.ErrorCode == Blocked);
        host.PathsIn("to").Should().HaveCount(listed.Count);
    }

    [Theory]
    [MemberData(nameof(RefusedHosts.All), MemberType = typeof(RefusedHosts))]
    public async Task Given_A_Start_Inside_The_Network_The_Crawl_Fails_And_Does_Not_Reach_It(string host)
    {
        // Arrange
        var inside = Site.InsideAt(host, "start");
        var request = Crawl(inside.AbsoluteUri) with
        {
            Sitemap = SitemapMode.Include
        };

        // Act
        var id = await StartAsync(request);
        var job = await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Assert
        job.Status.Should().Be(JobStatus.Failed);
        pages.Should().ContainSingle();
        pages[0].ErrorCode.Should().Be(Blocked);
        Site.IsReached(inside).Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Batch_Of_Addresses_Inside_The_Network_Every_Page_Fails_And_None_Is_Reached()
    {
        // Arrange
        var host = Site.NewHost();
        var direct = Site.AllInside("batch");
        var redirected = host.RedirectingTo(Site.AllInside("redirected"));
        var urls = direct.Concat(redirected).Select(url => url.AbsoluteUri).ToArray();

        // Act
        var id = await StartAsync(Batch(urls));
        var job = await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Assert
        Site.Reached("batch").Should().BeEmpty();
        Site.Reached("redirected").Should().BeEmpty();
        job.Completed.Should().Be(0);
        pages.Should().OnlyContain(page => page.ErrorCode == Blocked);
        host.PathsIn("to").Should().HaveCount(redirected.Count);
    }

    private static string RobotsNaming(IEnumerable<Uri> sitemaps) =>
        string.Join('\n', sitemaps.Select(file => $"Sitemap: {file}"));

    private static string IndexOf(IEnumerable<Uri> files)
    {
        var entries = files.Select(file => $"<sitemap><loc>{file}</loc></sitemap>");

        return $"<sitemapindex>{string.Concat(entries)}</sitemapindex>";
    }

    // With all a crawl may take, so nothing but the guard keeps it out
    private static CrawlRequest Everywhere(SiteHost host) =>
        Crawl(host.Url("/").AbsoluteUri) with
        {
            ExternalLinks = true,
            Sitemap = SitemapMode.Include
        };

    // A crawl passes over a file it can't read without a word, so the fetcher it reads them with is asked itself
    private async Task ShouldRefuseAsync(IReadOnlyList<Uri> files)
    {
        foreach (var file in files)
        {
            var request = FetchRequests.Page(file) with
            {
                Purpose = FetchPurpose.Sitemap
            };

            var fetch = () => Service<IPageFetcher>().FetchAsync(request, Ct) as Task;
            await fetch.Assert.FailsWithAsync(ErrorCode.BlockedAddress);
        }
    }
}
