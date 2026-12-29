using Crawlstone.Engine.Tests.Firecrawl.Support;
using Crawlstone.Engine.Tests.Jobs.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Firecrawl.Jobs;

public class LockdownBatchTests(JobsFixture fixture) : CompatJobsTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Batch_In_Lockdown_The_Site_Never_Hears_Of_It_Not_Even_For_Its_Robots_Txt()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var host = Fixture.Site.NewHost()
            .Robots("User-agent: *\nCrawl-delay: 1")
            .Answer("/1", SiteAnswers.Html("<p>Zirbenholz"))
            .Answer("/2", SiteAnswers.Html("<p>Zirbenholz"));
        string[] urls = [host.Url("/1").AbsoluteUri, host.Url("/2").AbsoluteUri];

        // Act
        var id = await StartedAsync(Batches, new { urls, lockdown = true }, key);
        var ended = await WaitForEndAsync(id);

        // Assert
        ended.Failed.Should().Be(2);
        host.Requests.Should().BeEmpty();
    }
}
