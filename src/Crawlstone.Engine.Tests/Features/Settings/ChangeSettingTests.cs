using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Live;
using Crawlstone.Engine.Tests.Features.Settings.Support;
using Crawlstone.Engine.Tests.Infrastructure.Settings.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Features.Settings;

public class ChangeSettingTests(SettingsFixture fixture) : SettingsTestBase(fixture)
{
    [Fact]
    public async Task The_New_Value_Applies_Without_A_Restart()
    {
        // Act
        var result = await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Default}");

        // Assert
        result.Outcome.Should().Be(SettingOutcome.Saved);
        result.State.Value.Should().Be($"{Settings.Delay.Default}");
        Host.Options<SampleOptions>().DelayMs.Should().Be(Settings.Delay.Default);
    }

    [Fact]
    public async Task Given_A_Second_Instance_It_Sees_The_Change_Without_A_Restart()
    {
        // Act
        await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Default}");

        // Assert
        await Other.WaitForOptionsAsync<SampleOptions>(options => options.DelayMs == Settings.Delay, Ct);
    }

    [Fact]
    public async Task The_Event_Holds_The_Old_And_The_New_Value_And_Who_Changed_It()
    {
        // Arrange
        await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Default}");

        // Act
        await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Updated}");

        // Assert
        var changed = await LastEventAsync();
        changed.UserName.Should().Be(Administrator.Name);
        changed.Data.Should().Be(new SettingChanged(
            Path: SampleOptions.DelayPath,
            OldValue: $"{Settings.Delay.Default}",
            NewValue: $"{Settings.Delay.Updated}",
            IsSecret: false));
    }

    [Fact]
    public async Task The_State_Says_Who_Changed_It_And_What_A_Reset_Brings_Back()
    {
        // Act
        var result = await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Default}");

        // Assert
        result.State.Default.Should().Be("250");
        result.State.ChangedBy.Should().Be(Administrator.Name);
        result.State.IsOverridden.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_List_It_Is_Stored_As_A_Whole()
    {
        // Act
        await ChangeAsync(SampleOptions.HostsPath, string.Join('\n', Settings.Hosts));

        // Assert
        Host.Options<SampleOptions>().Hosts.Should().Equal(Settings.Hosts);
    }

    [Fact]
    public async Task The_Open_Pages_Are_Told()
    {
        // Arrange
        var updates = new List<LiveUpdate>();
        using var subscription = Host.Services
            .GetRequiredService<ILiveFeed>()
            .Subscribe(LiveTopics.Settings, update =>
            {
                updates.Add(update);
                return Task.CompletedTask;
            });

        // Act
        await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Default}");

        // Assert
        updates.Should().Contain(new LiveUpdate(LiveTopics.Settings));
    }

    [Theory]
    [InlineData(SampleOptions.DelayPath, "60001", "Delay must be between 0 and 60000.")]
    [InlineData(SampleOptions.DelayPath, "", "Delay must be a whole number.")]
    [InlineData(SampleOptions.EnabledPath, "maybe", "Enabled must be true or false.")]
    [InlineData(SampleOptions.ModePath, "Sometimes", "Mode must be one of Auto, Always, Never.")]
    [InlineData(SampleOptions.UrlPath, "x", "The Base URL field is not a valid fully-qualified http, https, or ftp URL.")]
    [InlineData(SampleOptions.LowPath, "21", "Low must not be above High.")]
    [InlineData(SampleOptions.ApiKeyPath, " ", "API key needs a value.")]
    public async Task Given_A_Value_Not_Accepted_Nothing_Is_Stored(string path, string value, string problem)
    {
        // Arrange
        var before = await FetchStreamAsync(SettingOverrides.StreamId);

        // Act
        var result = await ChangeAsync(path, value);
        var after = await FetchStreamAsync(SettingOverrides.StreamId);

        // Assert
        after.Should().HaveCount(before.Count);
        result.Outcome.Should().Be(SettingOutcome.Refused);
        result.Problems.Should().Equal(problem);
    }

    [Fact]
    public async Task Given_A_Value_That_Would_Cost_Another_Override_It_Is_Refused()
    {
        // Arrange
        await ChangeAsync(SampleOptions.LowPath, "15");

        // Act
        var result = await ChangeAsync(SampleOptions.HighPath, "10");

        // Assert
        result.Outcome.Should().Be(SettingOutcome.Refused);
        result.Problems.Should().Equal("Low must not be above High.");
        Host.Options<SampleOptions>().Low.Should().Be(15);
    }

    [Fact]
    public async Task Given_The_Value_It_Has_Already_Nothing_Is_Stored()
    {
        // Arrange
        await ChangeAsync(SampleOptions.DelayPath, "750");
        var before = await FetchStreamAsync(SettingOverrides.StreamId);

        // Act
        var result = await ChangeAsync(SampleOptions.DelayPath, "0750");
        var after = await FetchStreamAsync(SettingOverrides.StreamId);

        // Assert
        after.Should().HaveCount(before.Count);
        result.Outcome.Should().Be(SettingOutcome.Unchanged);
    }

    [Fact]
    public async Task Given_An_Unknown_Setting_It_Is_Not_Found()
    {
        // Act
        var change = () => Runtime.ChangeAsync("Sample:Missing", "1", 0, Administrator, Ct);

        // Assert
        await change.Should()
            .ThrowAsync<CrawlstoneException>()
            .Where(exception => exception.Error.Code == ErrorCode.NotFound);
    }
}
