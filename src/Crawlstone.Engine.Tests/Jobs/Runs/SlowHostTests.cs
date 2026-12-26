using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Jobs.Options;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Runs;
using Crawlstone.Engine.Map.Requests;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Tests.Jobs.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Jobs.Runs;

public class SlowHostTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    // The last page starts well after this
    private const int TimeoutMs = 3_000;

    [Fact]
    public async Task Given_A_Crawl_Delay_No_Page_Runs_Out_Of_Time_While_It_Waits()
    {
        // Arrange
        var host = Fixture.Site.NewHost().Robots("User-agent: *\nCrawl-delay: 1");
        string[] paths = [.. Enumerable.Range(1, 7).Select(number => $"/{number}")];
        foreach (var path in paths)
        {
            host.Answer(path, SiteAnswers.Html("<p>Zirbenholz"));
        }

        var request = Batch([.. paths.Select(path => host.Url(path).AbsoluteUri)]) with
        {
            Concurrency = 7,
            Scrape = new ScrapeOptions
            {
                Request = new RequestOptions { TimeoutMs = TimeoutMs }
            }
        };

        // Act
        var id = await StartAsync(request);
        var job = await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Assert
        job.Completed.Should().Be(7);
        pages.Should().OnlyContain(page => page.Attempts == 0);
        host.Paths.Where(path => path != "/robots.txt").Should().BeEquivalentTo(paths);
    }

    [Fact]
    public async Task Given_A_Crawl_Delay_And_Pages_That_Redirect_None_Runs_Out_Of_Time()
    {
        // Arrange
        var host = Fixture.Site.NewHost().Robots("User-agent: *\nCrawl-delay: 1");
        var numbers = Enumerable.Range(1, 5).ToList();
        foreach (var number in numbers)
        {
            host.Answer($"/old/{number}", SiteAnswers.Redirect($"/{number}"));
            host.Answer($"/{number}", SiteAnswers.Html("<p>Zirbenholz"));
        }

        var urls = numbers.Select(number => host.Url($"/old/{number}").AbsoluteUri);

        // Act
        var id = await StartAsync(Impatient([.. urls]));
        var job = await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Assert
        job.Completed.Should().Be(5);
        pages.Should().OnlyContain(page => page.Attempts == 0);
        host.Paths.Where(path => path != "/robots.txt").Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public async Task Given_A_Crawl_Delay_The_Sitemaps_Keep_It_Too()
    {
        // Arrange
        var host = Fixture.Site.NewHost().Robots("User-agent: *\nCrawl-delay: 1\nSitemap: /sitemap.xml");
        host.Answer("/", SiteAnswers.Html("<p>Zirbenholz"));
        host.Answer("/listed", SiteAnswers.Html("<p>Zirbenholz"));
        host.Answer("/sitemap.xml", SiteAnswers.Redirect("/index.xml"));
        host.Answer("/index.xml", SiteAnswers.Text("<sitemapindex><sitemap><loc>/1.txt</loc></sitemap></sitemapindex>"));
        host.Answer("/1.txt", SiteAnswers.Text(host.Url("/listed").AbsoluteUri));
        var request = Crawl(host.Url("/").AbsoluteUri) with
        {
            Sitemap = SitemapMode.Include
        };

        // Act
        await WaitForEndAsync(await StartAsync(request));
        var visits = host.Requests.Where(visit => visit.Path != "/robots.txt").ToList();
        var gaps = visits
            .Zip(visits.Skip(1))
            .Select(pair => Service<NetworkClock>().Provider.GetElapsedTime(pair.First.At, pair.Second.At));

        // Assert
        visits.Select(visit => visit.Path).Should().Equal("/", "/sitemap.xml", "/index.xml", "/1.txt", "/listed");
        gaps.Should().OnlyContain(gap => gap > TimeSpan.FromSeconds(0.95));
    }

    [Fact]
    public async Task Given_Crawls_Whose_Sitemaps_Wait_For_Slow_Hosts_Other_Jobs_Have_The_Workers()
    {
        // Arrange
        var workers = Service<IOptionsMonitor<JobsOptions>>().CurrentValue.Workers;
        var starts = new HeldPages(workers);
        starts.Open();
        var sites = Enumerable
            .Range(0, workers)
            .Select(_ => Fixture.Site.NewHost().Robots("User-agent: *\nCrawl-delay: 30"))
            .Select(host => host.Answer("/", starts.Held(SiteAnswers.Html("<p>Zirbenholz"))))
            .ToList();

        var crawls = await Task.WhenAll(sites.Select(site =>
            StartAsync(Crawl(site.Url("/").AbsoluteUri) with { Sitemap = SitemapMode.Include })));

        await starts.Arrived.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);

        // Act
        var job = await WaitForEndAsync(await StartAsync(Batch(NewSite().Urls(20))));
        var asked = sites.SelectMany(site => site.Paths).ToList();
        await Task.WhenAll(crawls.Select(id => Canceller.CancelAsync(id, Member, Ct)));

        // Assert
        job.Completed.Should().Be(20);
        asked.Should().NotContain("/sitemap.xml");
    }

    [Fact]
    public async Task Given_As_Many_Slow_Hosts_With_Redirects_As_Workers_Other_Jobs_Go_On()
    {
        // Arrange
        var workers = Service<IOptionsMonitor<JobsOptions>>().CurrentValue.Workers;
        var redirects = new HeldPages(workers / 2);
        var urls = Enumerable
            .Range(0, workers)
            .Select(_ => Fixture.Site.NewHost().Robots("User-agent: *\nCrawl-delay: 30"))
            .Select(host => host.Answer("/", redirects.Held(SiteAnswers.Redirect("/next"))))
            .Select(host => host.Url("/").AbsoluteUri)
            .ToList();

        var slow = await Task.WhenAll(urls.Select(url => StartAsync(Batch(url))));
        await redirects.Arrived.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);

        // Act
        redirects.Open();
        var job = await WaitForEndAsync(await StartAsync(Batch(NewSite().Urls(20))));
        var held = Service<SlowShare>().Held;
        await Task.WhenAll(slow.Select(id => Canceller.CancelAsync(id, Member, Ct)));

        // Assert
        held.Should().Be(workers / 2);
        job.Completed.Should().Be(20);
    }

    [Fact]
    public async Task Given_Two_Instances_At_One_Slow_Host_No_Page_Runs_Out_Of_Time()
    {
        // Arrange
        var host = Fixture.Site.NewHost().Robots("User-agent: *\nCrawl-delay: 1");
        string[] urls = [.. Enumerable.Range(1, 4).Select(number => host.Url($"/{number}").AbsoluteUri)];
        var other = Fixture.Other.Services.GetRequiredService<JobStarter>();

        // Act
        var here = await StartAsync(Impatient(urls));
        var there = await other.StartBatchAsync(Impatient(urls), Member, key: null, Ct);
        await WaitForEndAsync(here);
        await WaitForEndAsync(there.Id);
        var pages = (await PagesOfAsync(here)).Concat(await PagesOfAsync(there.Id));

        // Assert
        pages.Should().HaveCount(8);
        host.Paths.Where(path => path != "/robots.txt").Should().HaveCount(8);
        pages.Should().OnlyContain(page => page.State == JobPageState.Completed && page.Attempts == 0);
    }

    [Fact]
    public async Task Given_More_Pages_That_Wait_For_A_Slow_Host_Than_The_Queue_Has_Places_Other_Jobs_Go_On()
    {
        // Arrange
        const int jobs = 26;
        var slow = Fixture.Site.NewHost().Robots("User-agent: *\nCrawl-delay: 30");
        string[] urls = [.. Enumerable.Range(1, 20).Select(number => slow.Url($"/{number}").AbsoluteUri)];
        var request = Batch(urls) with
        {
            Concurrency = 20
        };

        var waiting = await Task.WhenAll(Enumerable.Range(0, jobs).Select(_ => StartAsync(request)));

        // Act
        var id = await StartAsync(Batch(NewSite().Urls(20)));
        var job = await WaitForEndAsync(id);
        await Task.WhenAll(waiting.Select(other => Canceller.CancelAsync(other, Member, Ct)));

        // Assert
        job.Completed.Should().Be(20);
        slow.Paths.Should().HaveCountLessThanOrEqualTo(2);
    }

    [Fact]
    public async Task Given_Pages_That_Wait_For_A_Slow_Host_Other_Jobs_Have_The_Workers()
    {
        // Arrange
        var slow = Fixture.Site.NewHost().Robots("User-agent: *\nCrawl-delay: 30");
        var urls = Enumerable.Range(1, 20).Select(number => slow.Url($"/{number}").AbsoluteUri);
        var waiting = await StartAsync(Batch([.. urls]) with { Concurrency = 20 });

        // Act
        var id = await StartAsync(Batch(NewSite().Urls(20)));
        var job = await WaitForEndAsync(id);
        var other = await Canceller.CancelAsync(waiting, Member, Ct);

        // Assert
        job.Completed.Should().Be(20);
        other.Total.Should().Be(20);
        slow.Paths.Should().HaveCountLessThanOrEqualTo(2);
    }

    [Fact]
    public async Task Given_Pages_That_Need_A_Proxy_Nobody_Asks_The_Site_Directly_How_Slow_To_Be()
    {
        // Arrange
        var host = Fixture.Site.NewHost().Robots("User-agent: *\nCrawl-delay: 1");
        var request = Batch(host.Url("/").AbsoluteUri) with
        {
            Scrape = new ScrapeOptions
            {
                Request = new RequestOptions { Proxy = ProxyUse.Always }
            }
        };

        // Act
        var job = await WaitForEndAsync(await StartAsync(request));

        // Assert
        job.Failed.Should().Be(1);
        host.Requests.Should().BeEmpty();
    }

    // Five pages at once, none of which has the time to let the others pass
    private static BatchRequest Impatient(string[] urls) =>
        Batch(urls) with
        {
            Concurrency = 5,
            Scrape = new ScrapeOptions
            {
                Request = new RequestOptions { TimeoutMs = TimeoutMs }
            }
        };
}
