using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Results;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Bases;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Jobs;

[Trait("Category", "Live")]
public class LiveCrawlTests(PostgresServer server) : LiveTestBase(server)
{
    private const int Limit = 15;

    // A site made for being scraped
    [Fact(Skip = Off, SkipUnless = nameof(IsLive))]
    public async Task Given_A_Public_Site_A_Crawl_Ends_With_As_Many_Pages_As_Asked_For()
    {
        // Arrange
        await using var fixture = await StartAsync();
        var request = new CrawlRequest
        {
            Url = new Uri("https://quotes.toscrape.com/"),
            Limit = Limit
        };

        // Act
        var reader = fixture.Host.Services.GetRequiredService<JobReader>();
        var starter = fixture.Host.Services.GetRequiredService<JobStarter>();
        var started = await starter.StartCrawlAsync(request, Member, key: null, Ct);
        var job = await WaitForEndAsync(fixture, started.Id);
        var pages = await reader.ListPagesAsync(job.Id, new JobPageFilter(), Member, Ct);

        // Assert
        job.Status.Should().Be(JobStatus.Completed);
        job.Completed.Should().Be(Limit);

        pages.Items.Should().OnlyContain(page => page.StatusCode == 200);
        pages.Items.Select(page => page.Url).Should().OnlyHaveUniqueItems();
    }

    private static async Task<JobSummary> WaitForEndAsync(LiveFixture fixture, Guid id)
    {
        using var changed = new SemaphoreSlim(0);
        using var updates = fixture.Host.Services
            .GetRequiredService<ILiveFeed>()
            .Subscribe(LiveTopics.Job(id), SignalAsync);

        var reader = fixture.Host.Services.GetRequiredService<JobReader>();

        while (true)
        {
            var job = await reader.GetAsync(id, Member, Ct);
            if (job.Status is not JobStatus.Running) return job;

            var isChanged = await changed.WaitAsync(Timeouts.Tracked, Ct);
            isChanged.Should().BeTrue("the crawl goes on, and it stands at {0}", job);
        }

        Task SignalAsync(LiveUpdate update)
        {
            changed.Release();
            return Task.CompletedTask;
        }
    }
}
