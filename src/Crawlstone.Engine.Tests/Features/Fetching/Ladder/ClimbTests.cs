using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Fetching.Ladder;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Features.Fetching.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Features.Fetching.Ladder;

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
        finish.Should().Throw<CrawlstoneException>().Where(failure => failure.Error.Code == ErrorCode.ConnectionFailed);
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

    [Theory]
    [InlineData(StepResult.Ok, null)]
    [InlineData(StepResult.MayNeedScript, "Parts of the page may be missing, since its script did not run.")]
    [InlineData(StepResult.Empty, "The page shows no text and no image.")]
    [InlineData(StepResult.NeedsScript, "The page is filled by its script, which did not run.")]
    [InlineData(StepResult.Unfinished,
        "The page still waited for its script when it was read, so its content may be missing.")]
    public void Given_A_Page_Without_Its_Content_The_Outcome_Warns(StepResult result, string? expected)
    {
        // Arrange
        using var deadline = new Deadline(Timeouts.Fetch, new NetworkClock(TimeProvider.System), Ct);
        var climb = new Climb(FetchRequests.Page(new Uri($"https://{SiteHosts.Shop}/")), HostMemory.None, deadline);
        string[] warnings = expected is null ? [] : [expected];

        // Act
        climb.Add(Found(FetchRung.Http, result));

        // Assert
        climb.Finish().Warnings.Should().Equal(warnings);
    }

    [Fact]
    public void Given_A_Shell_And_What_The_Browser_Made_Of_It_The_Browser_S_Page_Counts()
    {
        // Arrange
        using var deadline = new Deadline(Timeouts.Fetch, new NetworkClock(TimeProvider.System), Ct);
        var climb = new Climb(FetchRequests.Page(new Uri($"https://{SiteHosts.Shop}/")), HostMemory.None, deadline);

        // Act
        climb.Add(Found(FetchRung.Http, StepResult.NeedsScript));
        climb.Add(Found(FetchRung.Browser, StepResult.Unfinished));

        // Assert
        climb.Finish().Rung.Should().Be(FetchRung.Browser);
    }

    private static AttemptReport Found(FetchRung rung, StepResult result)
    {
        var attempt = new FetchAttempt(rung, AttemptOutcome.Empty, null, 200, TimeSpan.Zero);

        return new AttemptReport(new LadderStep(rung, result), attempt, FetchedPages.Html(""), null);
    }

    private static AttemptReport Failed(FetchRung rung, StepResult result, ErrorCode code)
    {
        var failure = new CrawlstoneException(new CrawlstoneError(code, "It failed"));
        var attempt = new FetchAttempt(rung, AttemptOutcome.Failed, "It failed", null, TimeSpan.Zero);

        return new AttemptReport(new LadderStep(rung, result), attempt, null, failure);
    }
}
