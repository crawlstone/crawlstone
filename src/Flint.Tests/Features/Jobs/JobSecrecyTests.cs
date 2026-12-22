using Flint.Features.Fetching;
using Flint.Features.Scraping;
using Flint.Tests.Features.Jobs.Support;
using Flint.Tests.Features.Proxies.Support;
using Npgsql;

namespace Flint.Tests.Features.Jobs;

public class JobSecrecyTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Secret_Header_No_Table_Holds_It_In_Clear_And_Every_Page_Gets_It()
    {
        // Arrange
        var headers = new Dictionary<string, string>
        {
            ["Authorization"] = Job.Secret
        };

        var scrape = new ScrapeOptions
        {
            Request = new RequestOptions { Headers = headers }
        };

        var site = NewSite();
        var request = Batch(site.Urls(2)) with
        {
            Scrape = scrape
        };

        // Act
        await WaitForEndAsync(await StartAsync(request));
        var rows = await DatabaseText.WithAsync(Service<NpgsqlDataSource>(), [Job.Secret], Ct);

        // Assert
        rows.Should().BeEmpty();
        site.Visits.Should().HaveCount(2);
        site.Visits.Should().OnlyContain(visit => visit.Request.Headers["Authorization"] == Job.Secret);
    }
}
