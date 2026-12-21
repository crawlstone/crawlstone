using Flint.Features.Settings;
using Flint.Tests.Features.Settings.Support;
using Flint.Tests.Infrastructure.Settings.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Features.Settings;

public class ConcurrentChangeTests(SettingsFixture fixture) : SettingsTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Setting_Changed_Since_It_Was_Read_The_Change_Is_A_Conflict_With_The_New_State()
    {
        // Arrange
        var seen = OtherRuntime.Get(SampleOptions.DelayPath).Version;
        await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Default}");

        // Act
        var result = await OtherRuntime.ChangeAsync(
            SampleOptions.DelayPath, $"{Settings.Delay.Updated}", seen, OtherAdministrator, Ct);

        // Assert
        result.Outcome.Should().Be(SettingOutcome.Conflict);
        result.State.Value.Should().Be($"{Settings.Delay.Default}");
        result.State.ChangedBy.Should().Be(Administrator.Name);
    }

    [Fact]
    public async Task Given_Two_Administrators_At_Once_One_Change_Wins_And_The_Other_Is_A_Conflict()
    {
        // Arrange
        var version = Runtime.Get(SampleOptions.DelayPath).Version;

        // Act
        var results = await Task.WhenAll(
            Runtime.ChangeAsync(
                SampleOptions.DelayPath, $"{Settings.Delay.Default}", version, Administrator, Ct),
            OtherRuntime.ChangeAsync(
                SampleOptions.DelayPath, $"{Settings.Delay.Updated}", version, OtherAdministrator, Ct));

        // Assert
        results
            .Select(result => result.Outcome)
            .Should().BeEquivalentTo([SettingOutcome.Saved, SettingOutcome.Conflict]);
        results[0].State.Value.Should().Be(results[1].State.Value);
    }

    [Fact]
    public async Task Given_Two_Settings_Changed_At_Once_Both_Are_Saved()
    {
        // Arrange
        var delay = Runtime.Get(SampleOptions.DelayPath).Version;
        var mode = Runtime.Get(SampleOptions.ModePath).Version;

        // Act
        var results = await Task.WhenAll(
            Runtime.ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Default}", delay, Administrator, Ct),
            OtherRuntime.ChangeAsync(SampleOptions.ModePath, "Never", mode, OtherAdministrator, Ct));
        await Host.Services.GetRequiredService<StoredSettings>().ReloadAsync(Ct);
        await Other.Services.GetRequiredService<StoredSettings>().ReloadAsync(Ct);

        // Assert
        results.Should().OnlyContain(result => result.Outcome == SettingOutcome.Saved);
        Runtime.Get(SampleOptions.DelayPath).Value.Should().Be($"{Settings.Delay.Default}");
        Runtime.Get(SampleOptions.ModePath).Value.Should().Be("Never");
        OtherRuntime.Get(SampleOptions.DelayPath).Value.Should().Be($"{Settings.Delay.Default}");
        OtherRuntime.Get(SampleOptions.ModePath).Value.Should().Be("Never");
    }

    [Fact]
    public async Task Given_Two_Changes_At_Once_That_Contradict_Each_Other_One_Is_Refused()
    {
        // Arrange
        var low = Runtime.Get(SampleOptions.LowPath).Version;
        var high = Runtime.Get(SampleOptions.HighPath).Version;

        // Act
        var results = await Task.WhenAll(
            Runtime.ChangeAsync(SampleOptions.LowPath, "15", low, Administrator, Ct),
            OtherRuntime.ChangeAsync(SampleOptions.HighPath, "10", high, OtherAdministrator, Ct));

        // Assert
        results
            .Select(result => result.Outcome)
            .Should().BeEquivalentTo([SettingOutcome.Saved, SettingOutcome.Refused]);
    }

    [Fact]
    public async Task Given_A_Setting_Changed_And_Reset_Since_It_Was_Read_The_Change_Is_A_Conflict()
    {
        // Arrange
        var seen = Runtime.Get(SampleOptions.DelayPath).Version;
        await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Default}");
        await ResetAsync(SampleOptions.DelayPath);

        // Act
        var result = await Runtime.ChangeAsync(
            SampleOptions.DelayPath, $"{Settings.Delay.Updated}", seen, OtherAdministrator, Ct);

        // Assert
        result.Outcome.Should().Be(SettingOutcome.Conflict);
    }
}
