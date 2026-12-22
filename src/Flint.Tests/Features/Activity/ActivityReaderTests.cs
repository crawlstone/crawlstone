using Flint.Features.Activity;
using Flint.Infrastructure.Persistence;
using Flint.Tests.Features.Activity.Support;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Features.Activity;

public class ActivityReaderTests(ActivityFixture fixture) : ActivityTestBase(fixture)
{
    [Fact]
    public async Task Counts_The_Last_Day_By_The_Hour_And_Groups_Its_Failures()
    {
        // Arrange
        var ids = Host.Services.GetRequiredService<Ids>();
        var host = $"summary-{ids.New():N}.example";
        var now = Host.Services.GetRequiredService<TimeProvider>().GetUtcNow();
        var failed = RequestRecords.WithId(ids.New()) with
        {
            At = now,
            Host = host,
            Outcome = RequestOutcome.Failed,
            ErrorCode = "timeout"
        };

        await using var session = Host.Services.GetRequiredService<IDocumentStore>().LightweightSession();
        session.Store(failed, failed with { Id = ids.New() });
        await session.SaveChangesAsync(Ct);

        // Act
        var summary = await Host.Services.GetRequiredService<IActivityReader>().GetSummaryAsync(Ct);

        // Assert
        summary.Hours.Should().HaveCount(24);
        summary.Hours[^1].Failed.Should().BeGreaterThanOrEqualTo(2);
        summary.Failures.Should().Contain(new FailureGroup("timeout", host, 2));
        summary.Median.Should().NotBeNull();
    }
}
