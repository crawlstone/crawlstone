using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Options;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Fetch.Ladder;

public class HostProfilesTests(FetchingFixture fixture) : FetchingTestBase(fixture)
{
    private static readonly LadderStep Refused = new(FetchRung.Http, StepResult.Blocked);

    private static readonly LadderStep Rendered = new(FetchRung.Browser, StepResult.Ok);

    private readonly FakeTimeProvider _time = new(DateTimeOffset.UnixEpoch);

    private readonly FetchingOptions _options = new();

    [Fact]
    public async Task Given_A_Host_That_Needed_The_Browser_It_Is_Remembered_For_As_Long_As_Set()
    {
        // Arrange
        var url = Site.NewHost().Url("/");
        var profiles = NewProfiles();
        await profiles.LearnAsync(url, HostMemory.None, [Refused, Rendered], Ct);

        // Act
        _time.Advance(TimeSpan.FromHours(_options.RememberRungHours) - TimeSpan.FromTicks(1));
        var remembered = await profiles.FindAsync(url, Ct);

        _time.Advance(TimeSpan.FromTicks(1));
        var forgotten = await profiles.FindAsync(url, Ct);

        // Assert
        forgotten.Should().Be(HostMemory.None);
        remembered.Should().Be(new HostMemory(true, FetchRung.Browser));
    }

    [Fact]
    public async Task Given_Remembering_Switched_Off_Every_Page_Starts_Afresh()
    {
        // Arrange
        var url = Site.NewHost().Url("/");
        var profiles = NewProfiles();
        await profiles.LearnAsync(url, HostMemory.None, [Refused, Rendered], Ct);

        // Act
        _options.RememberRungHours = 0;
        var memory = await profiles.FindAsync(url, Ct);

        // Assert
        memory.Should().Be(HostMemory.None);
    }

    [Theory]
    [InlineData(StepResult.Blocked, false)]
    [InlineData(StepResult.Ok, true)]
    [InlineData(StepResult.TimedOut, true)]
    [InlineData(StepResult.NoBrowser, true)]
    public async Task Given_A_Remembered_Browser_That_No_Longer_Helps_The_Host_Is_Forgotten(
        StepResult result, bool isKept)
    {
        // Arrange
        var url = Site.NewHost().Url("/");
        var profiles = NewProfiles();
        await profiles.LearnAsync(url, HostMemory.None, [Refused, Rendered], Ct);
        var memory = await profiles.FindAsync(url, Ct);

        // Act
        await profiles.LearnAsync(url, memory, [new LadderStep(FetchRung.Browser, result)], Ct);
        var after = await profiles.FindAsync(url, Ct);

        // Assert
        after.IsKnown.Should().Be(isKept);
    }

    [Theory]
    [InlineData(StepResult.Blocked, true)]
    [InlineData(StepResult.Empty, true)]
    [InlineData(StepResult.NeedsScript, true)]
    [InlineData(StepResult.MayNeedScript, false)]
    [InlineData(StepResult.Broken, true)]
    [InlineData(StepResult.TimedOut, false)]
    [InlineData(StepResult.Unreachable, false)]
    public async Task Given_A_Rung_That_Helped_The_Host_Is_Learned_Only_From_What_The_Site_Did(
        StepResult first, bool isLearned)
    {
        // Arrange
        var url = Site.NewHost().Url("/");
        var profiles = NewProfiles();

        // Act
        await profiles.LearnAsync(url, HostMemory.None, [new LadderStep(FetchRung.Http, first), Rendered], Ct);
        var memory = await profiles.FindAsync(url, Ct);

        // Assert
        memory.IsKnown.Should().Be(isLearned);
    }

    private HostProfiles NewProfiles() =>
        new(Host.Services.GetRequiredService<IDocumentStore>(), _time, new FixedOptions<FetchingOptions>(_options));
}
