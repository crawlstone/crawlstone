using Flint.Features.Activity;
using Flint.Features.Activity.Demo;
using Flint.Features.ApiKeys;
using Flint.Features.Jobs;
using Flint.Infrastructure.DemoData;
using Flint.Tests.Features.Activity.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Features.Activity.Demo;

public class ActivityDemoDataTests(ActivityDemoFixture fixture)
    : TestBase(fixture), IClassFixture<ActivityDemoFixture>
{
    private ActivityDemoData Demo =>
        Host.Services
            .GetServices<IDemoData>()
            .OfType<ActivityDemoData>()
            .Single();

    [Fact]
    public async Task Given_A_Second_Run_It_Adds_Nothing_Twice()
    {
        // Arrange
        await Demo.SeedAsync(Ct);

        // Act
        await Demo.SeedAsync(Ct);

        // Assert
        await using var session = Host.Services.GetRequiredService<IDocumentStore>().QuerySession();
        var requests = await session.Query<RequestRecord>().CountAsync(Ct);
        var jobs = await session.Query<Job>().CountAsync(Ct);
        var keys = await Host.Services.GetRequiredService<ApiKeyAdministration>().ListAsync(Ct);

        requests.Should().Be(ActivityDemoFixture.Requests);
        jobs.Should().Be(2);
        keys.Should().HaveCount(2);
    }

    [Fact]
    public async Task Warns_Of_A_Cut_Page_Only_Where_A_Page_Was_Read()
    {
        // Act
        await Demo.SeedAsync(Ct);

        // Assert
        await using var session = Host.Services.GetRequiredService<IDocumentStore>().QuerySession();
        var records = await session.Query<RequestRecord>().ToListAsync(Ct);
        var warned = records.Where(record => record.Warnings.Count > 0).ToList();

        warned.Should().NotBeEmpty();
        warned.Should().OnlyContain(record => record.Fetch != null && record.Outcome == RequestOutcome.Succeeded);
    }
}
