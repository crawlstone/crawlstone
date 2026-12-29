using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Map.Discovery;
using Crawlstone.Engine.Map.Requests;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Tests.Map.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Map.Discovery;

// Against real answers, so the fetcher, robots.txt, the readers and the cache have to fit together
public class SiteMapperTests(MappingFixture fixture) : MappingTestBase(fixture)
{
    private const string Gaps =
        "Some sitemaps of the site could not be read, or not to their end, so pages may be missing.";

    [Theory]
    [InlineData(SitemapMode.Include, new[] { "/listed", "/both", "/", "/linked", "/cached" })]
    [InlineData(SitemapMode.Skip, new[] { "/", "/linked", "/both", "/cached" })]
    [InlineData(SitemapMode.Only, new[] { "/listed", "/both" })]
    public async Task Given_Pages_In_Several_Places_The_Mode_Decides_Which_Count(SitemapMode mode, string[] expected)
    {
        // Arrange
        var host = Fixture.Site.NewHost();
        host.Robots($"Sitemap: {host.Url("/maps/index.xml")}");
        host.Answer("/maps/index.xml", SitemapAnswers.Index("pages.xml", "missing.xml", "index.xml"));
        host.Answer("/maps/pages.xml", SitemapAnswers.Of(host.Url("/listed"), host.Url("/both")));
        host.Answer("/", SiteAnswers.Html("<a href=/linked>Links</a><a href=/both>Zirbe</a>"));
        await StoreAsync(host.Url("/cached"));

        // Act
        var result = await MapAsync(RequestOf(host) with { Sitemap = mode });

        // Assert
        PathsOf(result).Should().Equal(expected);
        result.Warnings.Should().BeEmpty();
        result.Links.Single(link => link.Url.AbsolutePath == "/both").Title
            .Should().Be(mode is SitemapMode.Only ? null : "Zirbe");
    }

    [Fact]
    public async Task Given_Addresses_That_Differ_By_Session_Tracking_Or_Order_Each_Page_Is_Listed_Once()
    {
        // Arrange
        var host = Fixture.Site.NewHost();
        host.Answer("/sitemap.xml", SitemapAnswers.Of(
            host.Url("/a?x=1&y=2"),
            host.Url("/a?y=2&x=1"),
            host.Url("/a?x=1&y=2&PHPSESSID=0123456789abcdef"),
            host.Url("/a;jsessionid=0123?x=1&y=2&utm_source=mail"),
            host.Url("/a/?x=1&y=2#top"),
            host.Url("/a?x=2&y=2")));
        var request = RequestOf(host) with
        {
            Sitemap = SitemapMode.Only,
            IgnoreQueryParameters = false
        };

        // Act
        var result = await MapAsync(request);

        // Assert
        PathsOf(result).Should().Equal("/a?x=1&y=2", "/a?x=2&y=2");
    }

    [Fact]
    public async Task Given_Queries_Are_Ignored_Pages_Are_Listed_Without_Them()
    {
        // Arrange
        var host = Fixture.Site.NewHost();
        host.Answer("/", SiteAnswers.Html("<a href='/list?page=1'>1</a><a href='/list?page=2'>2</a>"));

        // Act
        var result = await MapAsync(RequestOf(host));

        // Assert
        PathsOf(result).Should().Equal("/", "/list");
    }

    [Theory]
    [InlineData(true, new[] { "docs.test", "sub.docs.test" })]
    [InlineData(false, new[] { "docs.test" })]
    public async Task Given_Other_Hosts_In_A_Sitemap_Only_Those_Of_The_Site_Count(bool subdomains, string[] expected)
    {
        // Arrange
        var host = Fixture.Site.Host(SiteHosts.Docs);
        host.Answer("/sitemap.xml", SitemapAnswers.Of(
            host.Url("/"),
            Fixture.Site.Host(SiteHosts.SubDocs).Url("/a"),
            Fixture.Site.Host(SiteHosts.Other).Url("/a"),
            "http://127.0.0.1/admin",
            "http://docs.test.other.test/a",
            "javascript:alert(1)",
            "ftp://docs.test/a"));
        var request = RequestOf(host) with
        {
            Sitemap = SitemapMode.Only,
            IncludeSubdomains = subdomains
        };

        // Act
        var result = await MapAsync(request);

        // Assert
        result.Links.Select(link => link.Url.Host).Should().Equal(expected);
    }

    [Fact]
    public async Task Given_Links_To_A_Host_That_No_Name_Can_Be_Only_They_Are_Left_Out()
    {
        // Arrange
        const string unreadable = "http://\u0378.example/";
        var host = Fixture.Site.NewHost();
        host.Robots($"Sitemap: {unreadable}map.xml\nSitemap: {host.Url("/sitemap.xml")}");
        host.Answer("/sitemap.xml", SitemapAnswers.Of(unreadable, host.Url("/a")));
        host.Answer("/", SiteAnswers.Html($"<a href='{unreadable}'>1</a><a href='/b'>2</a>"));

        // Act
        var result = await MapAsync(RequestOf(host));

        // Assert
        PathsOf(result).Should().BeEquivalentTo("/", "/a", "/b");
    }

    [Fact]
    public async Task Given_Sitemaps_At_Private_Addresses_None_Is_Asked_And_The_Others_Count()
    {
        // Arrange
        var host = Fixture.Site.NewHost();
        host.Robots($"Sitemap: http://127.0.0.1:{Fixture.Site.Port}/private.xml\nSitemap: {host.Url("/good.xml")}");
        host.Answer("/good.xml", SitemapAnswers.Index(
            $"http://127.0.0.1:{Fixture.Site.Port}/nested.xml", host.Url("/pages.xml")));
        host.Answer("/pages.xml", SitemapAnswers.Of(host.Url("/a")));

        // Act
        var result = await MapAsync(RequestOf(host) with { Sitemap = SitemapMode.Only });

        // Assert
        PathsOf(result).Should().Equal("/a");
        Fixture.Site.Requests.Should().NotContain(sent => sent.Path == "/private.xml" || sent.Path == "/nested.xml");
    }

    [Fact]
    public async Task Given_More_Pages_Than_The_Limit_The_First_Are_Listed_And_A_Warning_Tells()
    {
        // Arrange
        var host = Fixture.Site.NewHost();
        host.Answer("/sitemap.xml", SitemapAnswers.Of(SitemapAnswers.Numbered("/", 20)));

        // Act
        var result = await MapAsync(RequestOf(host) with { Limit = 3 });

        // Assert
        PathsOf(result).Should().Equal("/1", "/2", "/3");
        result.Warnings.Should().Contain("The site has more pages than the limit of 3.");
    }

    [Fact]
    public async Task Given_A_Search_The_Best_Of_All_Pages_Come_First_And_Then_The_Limit_Counts()
    {
        // Arrange
        var host = Fixture.Site.NewHost();
        host.Answer("/", SiteAnswers.Html($"<a href=/x17>{Mapping.Title}</a>"));
        host.Answer("/sitemap.xml", SitemapAnswers.Of(SitemapAnswers.Numbered("/x", 20)));

        // Act
        var result = await MapAsync(RequestOf(host) with { Limit = 2, Search = Mapping.Title });

        // Assert
        PathsOf(result).Should().Equal("/x17", "/x1");
    }

    [Fact]
    public async Task Given_A_Sitemap_That_Never_Answers_What_Came_In_Time_Counts()
    {
        // Arrange
        var host = Fixture.Site.NewHost();
        var never = new TaskCompletionSource();
        host.Answer("/", SiteAnswers.Html("<a href=/a>Zirbe</a>"));
        host.Answer("/sitemap.xml", SiteAnswers.Held(never.Task, SitemapAnswers.Of("/b")));
        await StoreAsync(host.Url("/cached"));

        // Act
        var result = await MapAsync(RequestOf(host) with { TimeoutMs = 2_000 });

        // Assert
        PathsOf(result).Should().Equal("/", "/a", "/cached");
        result.Warnings.Should().Equal("The time of 2 seconds was over before everything was read.");
    }

    // A fetch that has the rest of the map's time can end a moment before the map's own timer
    [Fact]
    public async Task Given_A_Sitemap_That_Ends_With_The_Time_Of_The_Map_The_Time_Is_The_Reason()
    {
        // Arrange
        var time = new FakeTimeProvider();
        var host = Fixture.Site.NewHost();
        var explorer = Host.Services.GetRequiredService<SiteExplorer>();
        using var share = new AddressShare(new AddressRoom());
        using var deadline = new Deadline(TimeSpan.FromSeconds(2), new NetworkClock(time), Ct);
        host.Answer("/", SiteAnswers.Html("<a href=/a>Zirbe</a>"));
        host.Answer("/sitemap.xml", context =>
        {
            time.Advance(TimeSpan.FromMilliseconds(1_999));
            return SiteAnswers.Status(503)(context);
        });

        var request = RequestOf(host) with
        {
            TimeoutMs = 2_000
        };

        // Act
        var run = new MapRun(request, Member, deadline, share, new ProxyTraffic());
        var findings = await explorer.ExploreAsync(run, Ct);

        // Assert
        findings.Warnings.Should().Equal("The time of 2 seconds was over before everything was read.");
    }

    [Fact]
    public async Task Given_A_Site_That_Never_Answers_The_Map_Times_Out()
    {
        // Arrange
        var host = Fixture.Site.NewHost();
        var never = new TaskCompletionSource();
        host.Answer("/", SiteAnswers.Held(never.Task, SiteAnswers.Html("")));
        host.Answer("/sitemap.xml", SiteAnswers.Held(never.Task, SitemapAnswers.Of("/b")));

        // Act
        Func<Task> map = () => MapAsync(RequestOf(host) with { TimeoutMs = 2_000 });

        // Assert
        await map.Assert.FailsWithAsync(ErrorCode.Timeout);
    }

    [Fact]
    public async Task Given_Sitemaps_Without_End_The_Map_Ends_With_A_Warning()
    {
        // Arrange
        var host = Fixture.Site.NewHost();
        host.Robots(string.Join('\n', SitemapAnswers.Numbered("Sitemap: /maps/", 150)));

        foreach (var number in Enumerable.Range(1, 150))
        {
            host.Answer($"/maps/{number}", SitemapAnswers.Index(SitemapAnswers.Numbered($"/deep/{number}/", 50)));
        }

        // Act
        var result = await MapAsync(RequestOf(host) with { Sitemap = SitemapMode.Only });

        // Assert
        result.Links.Should().BeEmpty();
        result.Warnings.Should().Contain("No sitemap that lists a page was found.");
        result.Warnings.Should().Contain(Gaps);
        host.Paths.Count(path => path.StartsWith("/maps/") || path.StartsWith("/deep/")).Should().Be(200);
    }

    [Fact]
    public async Task Given_A_Start_Page_Robots_Txt_Closes_The_Sitemap_Is_Enough()
    {
        // Arrange
        var host = Fixture.Site.NewHost();
        host.Robots("User-agent: *\nDisallow: /");
        host.Answer("/sitemap.xml", SitemapAnswers.Of(host.Url("/a")));

        // Act
        var result = await MapAsync(RequestOf(host));

        // Assert
        PathsOf(result).Should().Equal("/a");
        result.Warnings.Should().ContainSingle(warning => warning.StartsWith("The start page could not be read."));
        host.Paths.Should().NotContain("/");
    }

    [Fact]
    public async Task Given_A_Site_Robots_Txt_Closes_Without_A_Sitemap_The_Map_Is_Denied()
    {
        // Arrange
        var host = Fixture.Site.NewHost().Robots("User-agent: *\nDisallow: /");

        // Act
        Func<Task> map = () => MapAsync(RequestOf(host));

        // Assert
        await map.Assert.FailsWithAsync(ErrorCode.RobotsDenied);
    }

    [Theory]
    [InlineData(SitemapMode.Include)]
    [InlineData(SitemapMode.Only)]
    public async Task Given_A_Site_That_Has_Moved_The_Sitemap_Of_The_New_One_Is_Read(SitemapMode mode)
    {
        // Arrange
        var moved = Fixture.Site.NewHost();
        var host = Fixture.Site.NewHost().Answer("/", SiteAnswers.Redirect(moved.Url("/")));
        moved.Answer("/", SiteAnswers.Html("<p>Zirbe"));
        moved.Answer("/sitemap.xml", SitemapAnswers.Of(moved.Url("/a")));

        // Act
        var result = await MapAsync(RequestOf(host) with { Sitemap = mode });

        // Assert
        result.Links[0].Url.Should().Be(moved.Url("/a"));
    }

    [Fact]
    public async Task Given_An_Error_Page_At_The_Start_Its_Links_Are_Left_Out()
    {
        // Arrange
        var host = Fixture.Site.NewHost();
        host.Answer("/", SiteAnswers.Html("<a href=/a>Zirbe</a>", 404));

        // Act
        var result = await MapAsync(RequestOf(host));

        // Assert
        result.Links.Should().BeEmpty();
        result.Warnings.Should().Equal("The start page answered with the status 404.");
    }

    [Fact]
    public async Task Given_Cached_Pages_Those_Of_The_Site_Count_Without_The_Queries_Of_Others()
    {
        // Arrange
        var host = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html("<p>Zirbe"));
        var other = Fixture.Site.NewHost();
        await StoreAsync(host.Url("/known"));
        await StoreAsync(other.Url("/foreign"));
        await StoreAsync(host.Url($"/reset?token={Mapping.Secret}"));
        var request = RequestOf(host) with
        {
            IgnoreQueryParameters = false
        };

        // Act
        var withCache = await MapAsync(request);
        var without = await MapAsync(request with { UseCache = false });

        // Assert
        PathsOf(withCache).Should().Equal("/", "/known");
        PathsOf(without).Should().Equal("/");
    }

    [Fact]
    public async Task Given_A_Hundred_Thousand_Pages_All_Are_Listed_In_Order()
    {
        // Arrange
        var host = Fixture.Site.NewHost();
        host.Answer("/sitemap.xml", SitemapAnswers.Index("/1.xml", "/2.xml", "/3.xml"));
        host.Answer("/1.xml", SitemapAnswers.Of(SitemapAnswers.Numbered("/first/", 50_000)));
        host.Answer("/2.xml", SitemapAnswers.Of(SitemapAnswers.Numbered("/second/", 50_000)));
        host.Answer("/3.xml", SitemapAnswers.Of(SitemapAnswers.Numbered("/third/", 50_000)));

        // Act
        var result = await MapAsync(RequestOf(host) with { Limit = 100_000, Search = "second 7" });

        // Assert
        result.Links.Should().HaveCount(100_000);
        result.Links[0].Url.AbsolutePath.Should().Be("/second/7");
        result.Links[^1].Url.AbsolutePath.Should().Be("/first/50000");
        result.Warnings.Should().Contain("The site has more pages than the limit of 100000.");
    }

    [Fact]
    public async Task Given_Addresses_That_Would_Fill_The_Memory_The_Map_Stops_With_A_Warning()
    {
        // Arrange
        var host = Fixture.Site.NewHost();
        var padding = new string('x', 1_900);
        host.Answer("/sitemap.xml", SitemapAnswers.Index(SitemapAnswers.Numbered("/maps/", 6)));

        foreach (var number in Enumerable.Range(1, 6))
        {
            var addresses = SitemapAnswers.Numbered($"/{number}/{padding}/", 5_000);
            host.Answer($"/maps/{number}", SitemapAnswers.Of(addresses));
        }

        // Act
        var result = await MapAsync(RequestOf(host) with { Search = "zirbe", Limit = 100_000 });

        // Assert
        result.Links.Sum(link => link.Url.AbsoluteUri.Length).Should().BeInRange(30_000_000, 40_000_000);
        result.Warnings.Should().Contain("The addresses of the site take too much room, so pages may be missing.");
        host.Paths.Should().NotContain("/maps/6");
    }

    [Fact]
    public async Task Given_Many_Addresses_Of_Few_Pages_They_Take_No_Room()
    {
        // Arrange
        var host = Fixture.Site.NewHost();
        var padding = new string('x', 1_900);
        host.Answer("/", SiteAnswers.Html("<a href=/linked>Zirbe</a>"));
        host.Answer("/sitemap.xml", SitemapAnswers.Index("/1.xml", "/2.xml", "/3.xml"));
        host.Answer("/1.xml", SitemapAnswers.Of(SitemapAnswers.Numbered($"/a?{padding}=", 10_000)));
        host.Answer("/2.xml", SitemapAnswers.Of(SitemapAnswers.Numbered($"/b?{padding}=", 10_000)));
        host.Answer("/3.xml", SitemapAnswers.Of(SitemapAnswers.Numbered($"/c?{padding}=", 10_000)));

        // Act
        var result = await MapAsync(RequestOf(host));

        // Assert
        PathsOf(result).Should().Equal("/a", "/b", "/c", "/", "/linked");
        result.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Other_Maps_That_Fill_The_Room_The_Caller_Is_Told_To_Come_Back()
    {
        // Arrange
        var host = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html("<p>Zirbe"));
        var room = Host.Services.GetRequiredService<AddressRoom>();
        var taken = 0;
        while (room.TryTake(1_000_000)) taken += 1_000_000;

        // Act
        Func<Task> map = () => MapAsync(RequestOf(host));
        var error = await map.Assert.FailsWithAsync(ErrorCode.RateLimited);
        room.Release(taken);

        // Assert
        error.RetryAfter.Should().NotBeNull();
    }

    [Fact]
    public async Task Given_A_Site_That_Has_Moved_Where_A_Sitemap_Hangs_The_Cached_Pages_There_Count()
    {
        // Arrange
        var never = new TaskCompletionSource();
        var moved = Fixture.Site.NewHost();
        var host = Fixture.Site.NewHost().Answer("/", SiteAnswers.Redirect(moved.Url("/")));
        moved.Answer("/", SiteAnswers.Html("<p>Zirbe"));
        moved.Answer("/sitemap.xml", SiteAnswers.Held(never.Task, SitemapAnswers.Of("/b")));
        await StoreAsync(moved.Url("/cached"));

        // Act
        var result = await MapAsync(RequestOf(host) with { TimeoutMs = 2_000 });

        // Assert
        PathsOf(result).Should().Equal("/", "/cached");
    }

    [Theory]
    [InlineData(404, false)]
    [InlineData(410, false)]
    [InlineData(403, true)]
    [InlineData(503, true)]
    public async Task Given_A_Named_Sitemap_That_Does_Not_Come_A_Warning_Tells_Unless_It_Is_Gone(
        int status, bool isMissed)
    {
        // Arrange
        var host = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html("<p>Zirbe"));
        host.Robots($"Sitemap: {host.Url("/map.xml")}");
        host.Answer("/map.xml", SiteAnswers.Status(status));

        // Act
        var result = await MapAsync(RequestOf(host));

        // Assert
        result.Warnings.Should().Equal(isMissed ? [Gaps] : []);
    }

    [Theory]
    [InlineData(403, false)]
    [InlineData(405, false)]
    [InlineData(503, true)]
    public async Task Given_No_Named_Sitemap_A_Refusal_At_The_Usual_Places_Means_There_Is_None(
        int status, bool isMissed)
    {
        // Arrange
        var host = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html("<p>Zirbe"));
        host.Answer("/sitemap.xml", SiteAnswers.Status(status));

        // Act
        var result = await MapAsync(RequestOf(host));

        // Assert
        result.Warnings.Should().Equal(isMissed ? [Gaps] : []);
    }

    [Fact]
    public async Task Given_A_Site_That_Answers_Everything_With_A_Page_No_Sitemap_Is_Missed()
    {
        // Arrange
        var host = Fixture.Site.NewHost();
        var page = SiteAnswers.Html("<!DOCTYPE html><html><body><p>Zirbe<br></body></html>");
        host.Answer("/", page).Answer("/sitemap.xml", page).Answer("/sitemap_index.xml", page);

        // Act
        var result = await MapAsync(RequestOf(host));

        // Assert
        result.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Date_In_The_Sitemap_The_Link_Has_It()
    {
        // Arrange
        var host = Fixture.Site.NewHost();
        host.Answer("/sitemap.xml", SitemapAnswers.Xml(
            "<urlset><url><loc>/a</loc><lastmod>2026-11-02</lastmod></url></urlset>"));

        // Act
        var result = await MapAsync(RequestOf(host) with { Sitemap = SitemapMode.Only });

        // Assert
        result.Links[0].LastModified.Should().Be(new DateTimeOffset(2026, 11, 2, 0, 0, 0, TimeSpan.Zero));
    }

    private async Task StoreAsync(Uri url)
    {
        var now = Fixture.Clock.GetUtcNow();
        var page = new CachedPage
        {
            Id = url.AbsoluteUri,
            Url = url,
            FinalUrl = url,
            StatusCode = 200,
            Rung = FetchRung.Http,
            IsRendered = false,
            FetchedAt = now,
            ExpiresAt = now.AddDays(7),
            BodyBlob = "none"
        };

        await using var session = NewSession();
        session.Store(page);
        await session.SaveChangesAsync(Ct);
    }
}
