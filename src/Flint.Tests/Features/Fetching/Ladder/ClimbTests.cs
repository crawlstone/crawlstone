using Flint.Features.Fetching;
using Flint.Features.Fetching.Ladder;
using Flint.Infrastructure.Errors;
using Flint.Tests.Features.Fetching.Support;
using Flint.Tests.Testing.Site;

namespace Flint.Tests.Features.Fetching.Ladder;

public class ClimbTests : UnitTestBase
{
    [Fact]
    public void Given_A_Site_That_Breaks_Off_And_No_Chrome_The_Failure_Is_The_Site_S()
    {
        // Arrange
        using var deadline = new Deadline(Timeouts.Fetch, new NetworkClock(TimeProvider.System), Ct);
        var climb = new Climb(FetchRequests.Page(new Uri($"https://{SiteHosts.Shop}/")), HostMemory.None, deadline);
        var finish = () => climb.Finish();

        // Act
        climb.Add(Failed(FetchRung.Http, StepResult.Broken, ErrorCode.ConnectionFailed));
        climb.Add(Failed(FetchRung.Browser, StepResult.NoBrowser, ErrorCode.Internal));

        // Assert
        finish.Should().Throw<FlintException>().Where(failure => failure.Error.Code == ErrorCode.ConnectionFailed);
    }

    [Theory]
    [InlineData(1, ErrorCode.Timeout)]
    [InlineData(30, ErrorCode.Unprocessable)]
    public void Given_A_File_Nothing_Read_The_Climb_Ends_With_A_Failure(int seconds, ErrorCode expected)
    {
        // Arrange
        using var deadline = new Deadline(TimeSpan.FromSeconds(seconds), new NetworkClock(TimeProvider.System), Ct);
        var climb = new Climb(FetchRequests.Page(new Uri($"https://{SiteHosts.Shop}/")), HostMemory.None, deadline);
        var attempt = new FetchAttempt(FetchRung.Browser, AttemptOutcome.Failed, "A file", null, TimeSpan.Zero);
        var step = new LadderStep(FetchRung.Browser, StepResult.Download);
        var finish = () => climb.Finish();

        // Act
        climb.Add(new AttemptReport(step, attempt, null, null));

        // Assert
        finish.Should().Throw<FetchException>().Where(failure => failure.Error.Code == expected);
        finish.Should().Throw<FetchException>().Where(failure => failure.Attempts.Contains(attempt));
    }

    private static AttemptReport Failed(FetchRung rung, StepResult result, ErrorCode code)
    {
        var failure = new FlintException(new FlintError(code, "It failed"));
        var attempt = new FetchAttempt(rung, AttemptOutcome.Failed, "It failed", null, TimeSpan.Zero);

        return new AttemptReport(new LadderStep(rung, result), attempt, null, failure);
    }
}
