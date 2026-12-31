using Crawlstone.Engine.ApiKeys;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Tests.Jobs.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;

namespace Crawlstone.Engine.Tests.Jobs;

// A host whose keys belong together, as those of one customer
public class JobSharingTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    [Fact]
    public async Task Given_Keys_That_Belong_Together_Each_Reads_The_Jobs_Of_The_Other()
    {
        // Arrange
        var (starting, reading) = await GivenSharingAsync();
        var id = await StartAsync(Batch(NewSite().Urls(2)), starting);
        await WaitForEndAsync(id);

        // Act
        var job = await Reader.GetAsync(id, CallerOf(reading), Ct);
        var pages = await Reader.ListPagesAsync(id, new JobPageFilter(), CallerOf(reading), Ct);
        var listed = await Reader.ListAsync(new JobFilter(), CallerOf(reading), Ct);

        // Assert
        job.Status.Should().Be(JobStatus.Completed);
        pages.Items.Should().HaveCount(2);
        listed.Items.Should().ContainSingle(item => item.Id == id);
    }

    [Fact]
    public async Task Given_A_Shared_Job_Only_Its_Own_Key_Changes_It()
    {
        // Arrange
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var (starting, reading) = await GivenSharingAsync();
        var id = await StartAsync(Batch(site.Url("/a")), starting);
        await held.Arrived.WaitAsync(Ct);

        // Act
        Func<Task> cancel = () => Canceller.CancelAsync(id, CallerOf(reading), Ct);
        Func<Task> append = () => Service<BatchAppender>().AppendAsync(
            id, [site.Url("/b")], ignoreInvalidUrls: false, CallerOf(reading), Ct);

        // Assert
        await cancel.Assert.FailsWithAsync(ErrorCode.Forbidden);
        await append.Assert.FailsWithAsync(ErrorCode.Forbidden);
        var ended = await Canceller.CancelAsync(id, CallerOf(starting), Ct);
        ended.Status.Should().Be(JobStatus.Cancelled);
    }

    // As whoever ends the jobs of a revoked key
    [Fact]
    public async Task Given_No_Request_With_The_Key_It_Gets_Its_Own_Jobs_Alone()
    {
        // Arrange
        var (starting, reading) = await GivenSharingAsync();
        var id = await StartAsync(Batch(NewSite().Url("/a")), starting);
        var caller = CallerOf(reading) with { Kind = CallerKind.Job };

        // Act
        var listed = await Reader.ListAsync(new JobFilter(), caller, Ct);
        Func<Task> get = () => Reader.GetAsync(id, caller, Ct);

        // Assert
        listed.Items.Should().BeEmpty();
        await get.Assert.FailsWithAsync(ErrorCode.NotFound);
    }

    [Fact]
    public async Task Given_A_Key_Of_Somebody_Else_There_Is_No_Such_Job()
    {
        // Arrange
        var (starting, _) = await GivenSharingAsync();
        var stranger = await IssueKeyAsync($"{Job.Member} stranger");
        var id = await StartAsync(Batch(NewSite().Url("/a")), starting);

        // Act
        var listed = await Reader.ListAsync(new JobFilter(), CallerOf(stranger), Ct);
        Func<Task> get = () => Reader.GetAsync(id, CallerOf(stranger), Ct);
        Func<Task> cancel = () => Canceller.CancelAsync(id, CallerOf(stranger), Ct);

        // Assert
        listed.Items.Should().BeEmpty();
        await get.Assert.FailsWithAsync(ErrorCode.NotFound);
        await cancel.Assert.FailsWithAsync(ErrorCode.NotFound);
    }

    private async Task<(IssuedApiKey Starting, IssuedApiKey Reading)> GivenSharingAsync()
    {
        var starting = await IssueKeyAsync($"{Job.Member} starting");
        var reading = await IssueKeyAsync($"{Job.Member} reading");
        Fixture.Sharing.Share(starting.Id, reading.Id);

        return (starting, reading);
    }
}
