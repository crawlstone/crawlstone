using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Results;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Map.Requests;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Tests.Scrape.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Jobs.Crawls;

// A crawl that logs in, in a real Chrome, past pages that lead to other sites with a login of their own
public class CrawlLoginTests(ActionFixture fixture) : TestBase(fixture), IClassFixture<ActionFixture>
{
    private static Caller Member => new(CallerKind.User, null, "Anna Gruber");

    [Fact]
    public async Task Given_Pages_Of_Other_Sites_Only_The_Crawled_One_Gets_The_Password()
    {
        // Arrange
        var linked = Fixture.Site.NewHost().WithLogin();
        var reached = Fixture.Site.NewHost().WithLogin();
        var site = Fixture.Site.NewHost().WithLogin("/plain");
        var links = $"""<a href="{linked.Url("/")}">1</a><a href="/away">2</a><a href="{site.Url("/plain")}">3</a>""";
        site.Answer("/", SiteAnswers.Html($"{LoginSite.Html}{links}"));
        site.Answer("/away", SiteAnswers.Redirect(reached.Url("/")));

        // Act
        var job = await CrawlAsync(site.SecureUrl("/"));

        // Assert
        job.Completed.Should().Be(4);
        job.Warnings.Should().ContainSingle();
        job.Warnings[0].Should().StartWith("3 pages were read without the job's actions");
        linked.Paths.Should().Contain("/");
        reached.Paths.Should().Contain("/");
        linked.Got.Should().BeEmpty();
        reached.Got.Should().BeEmpty();
        site.Got.Should().BeEquivalentTo(["a", "b", "c"]);
    }

    private async Task<JobSummary> CrawlAsync(Uri url)
    {
        var scrape = new ScrapeOptions
        {
            Request = new RequestOptions { SkipTlsVerification = true },
            Browser = new BrowserOptions { Actions = [new TypeAction { Selector = "#password", Text = "abc" }] }
        };

        var crawl = new CrawlRequest
        {
            Url = url,
            Scrape = scrape,
            ExternalLinks = true,
            Sitemap = SitemapMode.Skip
        };

        var job = await Host.Services.GetRequiredService<JobStarter>().StartCrawlAsync(crawl, Member, key: null, Ct);

        return await WaitForEndAsync(job.Id);
    }

    private async Task<JobSummary> WaitForEndAsync(Guid id)
    {
        var reader = Host.Services.GetRequiredService<JobReader>();
        using var changed = new SemaphoreSlim(0);
        using var updates = Host.Services.GetRequiredService<ILiveFeed>().Subscribe(LiveTopics.Job(id), SignalAsync);
        var job = await reader.GetAsync(id, Member, Ct);

        while (job.Status is JobStatus.Running)
        {
            await changed.WaitAsync(Ct);
            job = await reader.GetAsync(id, Member, Ct);
        }

        return job;

        Task SignalAsync(LiveUpdate update)
        {
            changed.Release();
            return Task.CompletedTask;
        }
    }
}
