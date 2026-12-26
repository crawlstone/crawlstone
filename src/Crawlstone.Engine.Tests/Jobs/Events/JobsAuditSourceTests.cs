using Crawlstone.Engine.Audit.Entries;
using Crawlstone.Engine.Audit.Log;
using Crawlstone.Engine.Tests.Jobs.Support;

namespace Crawlstone.Engine.Tests.Jobs.Events;

public class JobsAuditSourceTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Cancelled_Job_Its_Start_And_Its_Cancel_Name_The_Member()
    {
        // Arrange
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var id = await StartAsync(Batch(site.Urls(3)));
        await Canceller.CancelAsync(id, Member, Ct);

        // Act
        var entries = await EntriesOfAsync(site);

        // Assert
        entries.Should().OnlyContain(entry => entry.Area == "Jobs" && entry.Actor == Job.Member);
        entries
            .Select(entry => entry.Action)
            .Should().BeEquivalentTo(
                $"started a batch scrape of {site.Host}",
                $"cancelled a batch scrape of {site.Host}");
        entries
            .SelectMany(entry => entry.Changes)
            .Should().Equal(new AuditChange("Pages", null, "0 of 3"));
    }

    [Fact]
    public async Task Given_A_Job_That_Ends_By_Itself_Its_End_Names_Nobody()
    {
        // Arrange
        var site = NewSite();
        await WaitForEndAsync(await StartAsync(Batch(site.Urls(2))));

        // Act
        var entries = await EntriesOfAsync(site);
        var end = entries.SingleOrDefault(entry => entry.Action == $"finished a batch scrape of {site.Host}");

        // Assert
        end.Should().NotBeNull();
        end!.Actor.Should().BeNull();
        end.Changes.Should().Equal(new AuditChange("Pages", null, "2 of 2"));
    }

    private async Task<List<AuditEntry>> EntriesOfAsync(ScriptedSite site)
    {
        var filter = new AuditFilter
        {
            Area = "Jobs"
        };

        var entries = await Service<AuditLog>().ListAsync(filter, after: null, count: 200, Ct);

        return [.. entries.Where(entry => entry.Action.EndsWith($" {site.Host}", StringComparison.Ordinal))];
    }
}
