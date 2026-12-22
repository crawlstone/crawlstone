using Flint.Features.Activity;
using Flint.Features.Jobs.Demo;
using Flint.Infrastructure.DemoData;
using Flint.Tests.Features.Activity.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Features.Jobs.Demo;

public class JobsDemoDataTests(ActivityDemoFixture fixture) : TestBase(fixture), IClassFixture<ActivityDemoFixture>
{
    private JobsDemoData Demo =>
        Host.Services
            .GetServices<IDemoData>()
            .OfType<JobsDemoData>()
            .Single();

    [Fact]
    public async Task Given_A_Second_Run_Two_Jobs_Run()
    {
        // Arrange
        await Demo.SeedAsync(Ct);

        // Act
        await Demo.SeedAsync(Ct);
        var running = await Host.Services.GetRequiredService<IRunningJobs>().ListAsync(10, Ct);

        // Assert
        running.Select(job => job.Kind).Should().BeEquivalentTo([RequestKind.Crawl, RequestKind.Batch]);
        running.Select(job => (job.Done, job.Total)).Should().BeEquivalentTo([(74, 128), (31, 40)]);
    }
}
