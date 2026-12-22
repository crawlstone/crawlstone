using Flint.Features.Fetching;
using Flint.Features.Jobs;
using Flint.Features.Scraping;
using Flint.Tests.Features.Jobs.Support;
using Flint.Tests.Testing.Site;

namespace Flint.Tests.Features.Jobs.Running;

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
}
