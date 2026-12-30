using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Jobs.Support;
using Crawlstone.Engine.Tests.Scrape.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;

namespace Crawlstone.Engine.Tests.Jobs.Runs;

// Callers who brought a model of their own, which hangs
public class ModelOwnerTests(ModelFixture fixture)
    : ModelJobsTestBase(fixture), IClassFixture<ModelFixture>, IAsyncLifetime
{
    // An eighth of the 16 places, for callers and for jobs each
    private const int PlacesOfOwner = 2;

    private const int WaitingOfOwner = 4;

    private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private Caller Other => Member with { Name = $"{Member.Name} 2" };

    private static ScrapeOptions OnlyJson => new() { Formats = [new JsonFormat { Prompt = "The price." }] };

    public ValueTask InitializeAsync()
    {
        Model.AlwaysSays(Answer, _gate.Task);
        Service<ScriptedOwners>().Add(Member);
        Service<ScriptedOwners>().Add(Other);
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task Given_A_Job_Whose_Owners_Model_Hangs_The_Job_Of_Another_Gets_Its_Places()
    {
        // Arrange
        var slow = await StartAsync(Batch(NewSite(12), 12, Json));
        await Model.WaitForCallsAsync(PlacesOfOwner, Ct);

        // Act
        var other = Noted(await Service<JobStarter>().StartBatchAsync(
            Batch(NewSite(PlacesOfOwner), PlacesOfOwner, Json), Other, key: null, Ct));
        await Model.WaitForCallsAsync(2 * PlacesOfOwner, Ct);
        await WaitForFreeWorkersAsync();
        var held = Places.HeldByJobs;
        _gate.SetResult();
        var jobs = await Task.WhenAll(WaitForEndAsync(slow), WaitForEndAsync(other));

        // Assert
        held.Should().Be(2 * PlacesOfOwner);
        jobs.Select(job => job.Completed).Should().Equal(12, PlacesOfOwner);
    }

    [Fact]
    public async Task Given_An_Owner_With_A_Full_Line_The_Next_Scrape_Is_Refused_And_That_Of_Another_Is_Not()
    {
        // Arrange
        var site = NewSite(1);
        var request = OnlyJson.For(site.Url("/1"));
        var hanging = Enumerable
            .Range(0, PlacesOfOwner + WaitingOfOwner)
            .Select(_ => Service<IScraper>().ScrapeAsync(request, Member, Ct))
            .ToList();
        await WaitForFullLineAsync();

        // Act
        var refused = await Record.ExceptionAsync(() => Service<IScraper>().ScrapeAsync(request, Member, Ct));
        var other = Service<IScraper>().ScrapeAsync(request, Other, Ct);
        await Model.WaitForCallsAsync(PlacesOfOwner + 1, Ct);
        _gate.SetResult();
        await Task.WhenAll(hanging);
        var result = await other;

        // Assert
        refused.Assert.Refused(ErrorCode.RateLimited);
        result.Json!.Value.GetRawText().Should().Be(Answer);
    }

    private async Task WaitForFullLineAsync()
    {
        while (Places.FindRefusal(Member.Name) is null)
        {
            Ct.ThrowIfCancellationRequested();
            await Task.Yield();
        }
    }

    public async ValueTask DisposeAsync()
    {
        _gate.TrySetResult();
        await WaitForNothingHeldAsync();
    }
}
