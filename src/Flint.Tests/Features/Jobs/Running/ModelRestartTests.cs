using Flint.Features.Jobs;
using Flint.Features.Jobs.Events;
using Flint.Tests.Features.Jobs.Support;
using Flint.Tests.Features.Scraping.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Features.Jobs.Running;

// On a host of its own, which it stops
public sealed class ModelRestartTests(PostgresServer server) : IAsyncLifetime
{
    private const int Pages = 12;

    private readonly ModelFixture _fixture = new(server);

    private RestartedJobs _jobs = null!;

    public async ValueTask InitializeAsync()
    {
        await _fixture.InitializeAsync();
        _jobs = new RestartedJobs(_fixture);
    }

    [Fact]
    public async Task Given_Pages_At_The_Model_And_Before_It_A_Restart_Ends_Each_Of_Them_Once()
    {
        // Arrange
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var id = await _jobs.HangAsync(Pages, gate.Task);

        // Act
        await _jobs.StopAsync();
        gate.SetResult();
        await using var next = await _fixture.StartAgainAsync();
        var (job, pages, ends) = await _jobs.EndOfAsync(next, id);

        // Assert
        job.Completed.Should().Be(Pages);
        ends.Should().Equal(typeof(JobStarted), typeof(JobCompleted));
        pages.Should().HaveCount(Pages);
        pages.Should().OnlyContain(page => page.State == JobPageState.Completed && page.Starts == 0);
    }

    public ValueTask DisposeAsync() => _fixture.DisposeAsync();

    // The helpers of the base, for a host that is started again
    private sealed class RestartedJobs(ModelFixture fixture) : ModelJobsTestBase(fixture)
    {
        public Task StopAsync() => Host.StopAsync(Ct);

        public async Task<Guid> HangAsync(int pages, Task gate)
        {
            var held = new HeldPages(pages);
            held.Open();
            Model.AlwaysSays(Answer, gate);
            var id = await StartAsync(Batch(NewSite(pages, held), pages, Json));
            await held.Arrived.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);
            await Model.WaitForCallsAsync(PlacesOfJobs, Ct);

            return id;
        }

        public async Task<(JobSummary Job, IReadOnlyList<JobPage> Pages, IReadOnlyList<Type> Ends)> EndOfAsync(
            IAlbaHost host, Guid id)
        {
            var job = await WaitForEndAsync(host, id);
            await using var session = host.Services
                .GetRequiredService<IDocumentStore>()
                .QuerySession();
            var pages = await session
                .Query<JobPage>()
                .Where(page => page.JobId == id)
                .ToListAsync(Ct);
            var events = await session.Events.FetchStreamAsync(id, token: Ct);

            return (job, pages, [.. events.Select(e => e.EventType)]);
        }
    }
}
