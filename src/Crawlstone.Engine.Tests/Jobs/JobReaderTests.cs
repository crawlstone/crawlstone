using Crawlstone.Engine.Infrastructure.Blobs;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Jobs.Options;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Tests.Jobs.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Marten;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Jobs;

public class JobReaderTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    [Fact]
    public async Task Given_Pages_That_Expire_While_They_Are_Read_The_Answer_Is_Not_Found()
    {
        // Arrange
        var id = await StartAsync(Batch(NewSite().Urls(3)));
        await WaitForEndAsync(id);

        var clock = new FakeTimeProvider(Fixture.Clock.GetUtcNow())
        {
            AutoAdvanceAmount = TimeSpan.FromHours(new JobsOptions().RetentionHours)
        };

        var reader = new JobReader(Service<IDocumentStore>(), Service<IBlobStore>(), Service<IJobSharing>(), Service<IOptionsMonitor<JobsOptions>>(), clock);

        // Act
        Func<Task> list = () => reader.ListPagesAsync(id, new JobPageFilter(), Member, Ct);

        // Assert
        await list.Assert.FailsWithAsync(ErrorCode.NotFound);
    }

    [Fact]
    public async Task Given_A_Result_That_Goes_While_The_Pages_Are_Read_The_Answer_Is_Not_Found()
    {
        // Arrange
        var id = await StartAsync(Batch(NewSite().Urls(3)));
        await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);
        await using var session = NewSession();
        await Service<IBlobStore>().DeleteAsync(session, pages[1].ResultBlob!, Ct);
        await session.SaveChangesAsync(Ct);

        // Act
        Func<Task> list = () =>
            Reader.ListPagesAsync(id, new JobPageFilter(Include: JobPageExtra.Content), Member, Ct);

        // Assert
        await list.Assert.FailsWithAsync(ErrorCode.NotFound);
    }
}
