using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Tests.Features.Settings.Support;
using Crawlstone.Engine.Tests.Infrastructure.Settings.Support;

namespace Crawlstone.Engine.Tests.Features.Settings;

public class ResetSettingTests(SettingsFixture fixture) : SettingsTestBase(fixture)
{
    [Fact]
    public async Task The_Bootstrap_Value_Applies_Again_On_Every_Instance()
    {
        // Arrange
        await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Default}");
        await Other.WaitForOptionsAsync<SampleOptions>(options => options.DelayMs == Settings.Delay, Ct);

        // Act
        var result = await ResetAsync(SampleOptions.DelayPath);

        // Assert
        result.State.Value.Should().Be("250");
        result.State.IsOverridden.Should().BeFalse();
        await Other.WaitForOptionsAsync<SampleOptions>(options => options.DelayMs == 250, Ct);
    }

    [Fact]
    public async Task The_Event_Holds_The_Value_It_Had_And_The_One_It_Has_Now()
    {
        // Arrange
        await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Default}");

        // Act
        await ResetAsync(SampleOptions.DelayPath);

        // Assert
        var reset = await LastEventAsync();
        reset.Data.Should().Be(new SettingReset(
            Path: SampleOptions.DelayPath,
            OldValue: $"{Settings.Delay.Default}",
            NewValue: "250",
            IsSecret: false));
    }

    [Fact]
    public async Task Given_A_Setting_Never_Changed_Nothing_Is_Stored()
    {
        // Arrange
        var before = await FetchStreamAsync(SettingOverrides.StreamId);

        // Act
        var result = await ResetAsync(SampleOptions.EnabledPath);
        var after = await FetchStreamAsync(SettingOverrides.StreamId);

        // Assert
        after.Should().HaveCount(before.Count);
        result.Outcome.Should().Be(SettingOutcome.Unchanged);
    }

    [Fact]
    public async Task Given_A_Setting_Another_Override_Relies_On_It_Is_Refused()
    {
        // Arrange
        await ChangeAsync(SampleOptions.HighPath, "40");
        await ChangeAsync(SampleOptions.LowPath, "30");

        // Act
        var result = await ResetAsync(SampleOptions.HighPath);

        // Assert
        result.Outcome.Should().Be(SettingOutcome.Refused);
        result.Problems.Should().Equal("Low must not be above High.");
        Host.Options<SampleOptions>().High.Should().Be(40);
    }
}
