using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Settings;
using Crawlstone.Engine.Settings.Results;
using Crawlstone.Engine.Tests.Infrastructure.Settings.Support;
using Crawlstone.Engine.Tests.Settings.Support;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Settings.Changes;

public class SettingsEditorTests(SettingsFixture fixture) : SettingsTestBase(fixture)
{
    private string Delay => $"{Settings.Delay.Default}";

    [Fact]
    public async Task Given_A_Change_Every_Instance_Has_It_Through_The_Options_Alone()
    {
        // Act
        var result = await ChangeAsync(SampleOptions.DelayPath, Delay);

        // Assert
        result.Outcome.Should().Be(SettingOutcome.Saved);
        Host.Options<SampleOptions>().Delay.Should().Be(Delay);
        await Other.WaitForOptionsAsync<SampleOptions>(options => options.Delay == Delay, Ct);
    }

    [Fact]
    public async Task Given_A_Change_A_Consumer_That_Took_The_Start_Value_Keeps_It()
    {
        // Arrange
        var atStart = Host.Services.GetRequiredService<IOptions<SampleOptions>>().Value.Delay;

        // Act
        await ChangeAsync(SampleOptions.DelayPath, Delay);

        // Assert
        Host.Services.GetRequiredService<IOptions<SampleOptions>>().Value.Delay.Should().Be(atStart);
    }

    [Fact]
    public async Task Given_Two_Values_Valid_Only_Together_One_Save_Takes_Both()
    {
        // Arrange
        await ChangeAsync(SampleOptions.UrlPath, "http://sample.example/");
        var alone = await ChangeAsync(SampleOptions.ApiKeyPath, Settings.Secret);

        // Act
        var together = await SaveAsync(new Dictionary<string, string?>
        {
            [nameof(SampleOptions.Url)] = "https://new.example/",
            [nameof(SampleOptions.ApiKey)] = Settings.Secret
        });

        // Assert
        alone.Outcome.Should().Be(SettingOutcome.Refused);
        together.Outcome.Should().Be(SettingOutcome.Saved);
        Host.Options<SampleOptions>().Url.Should().Be("https://new.example/");
        Host.Options<SampleOptions>().ApiKey.Should().Be(Settings.Secret.Default);
    }

    [Fact]
    public async Task Given_A_Value_Out_Of_Range_The_Last_One_Stays_And_The_Failure_Names_The_Label()
    {
        // Arrange
        await ChangeAsync(SampleOptions.DelayPath, Delay);

        // Act
        var result = await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Invalid}");

        // Assert
        result.Outcome.Should().Be(SettingOutcome.Refused);
        result.Failures.Should().Equal(
            new SettingFailure(nameof(SampleOptions.Delay), "Delay must be between 0 and 60000."));
        Host.Options<SampleOptions>().Delay.Should().Be(Delay);
    }

    [Fact]
    public async Task Given_A_Change_Since_The_Revision_It_Is_A_Conflict_On_Any_Instance()
    {
        // Arrange
        var before = await StateAsync();
        await ChangeAsync(SampleOptions.DelayPath, Delay);
        var values = new Dictionary<string, string?>
        {
            [nameof(SampleOptions.Delay)] = "1"
        };

        // Act
        var result = await Other.Services
            .GetRequiredService<ISettingsEditor>()
            .SaveAsync(SampleOptions.Editable, values, before.Revision, OtherAdministrator, Ct);

        // Assert
        result.Outcome.Should().Be(SettingOutcome.Conflict);
        Host.Options<SampleOptions>().Delay.Should().Be(Delay);
    }

    [Fact]
    public async Task Given_Changes_At_Once_With_One_Revision_Only_One_Is_Saved()
    {
        // Arrange
        var before = await StateAsync();
        ISettingsEditor[] editors = [Editor, Other.Services.GetRequiredService<ISettingsEditor>()];

        // Act
        var results = await Task.WhenAll(Enumerable.Range(1, 10).Select(number =>
        {
            var values = new Dictionary<string, string?>
            {
                [nameof(SampleOptions.Delay)] = $"{number}"
            };

            return editors[number % 2].SaveAsync(SampleOptions.Editable, values, before.Revision, Administrator, Ct);
        }));

        // Assert
        results.Count(result => result.Outcome is SettingOutcome.Saved).Should().Be(1);
        results.Count(result => result.Outcome is SettingOutcome.Conflict).Should().Be(9);
    }

    [Fact]
    public async Task Given_A_Reset_The_Configured_Value_Applies_Everywhere()
    {
        // Arrange
        await ChangeAsync(SampleOptions.DelayPath, Delay);
        await Other.WaitForOptionsAsync<SampleOptions>(options => options.Delay == Delay, Ct);

        // Act
        await ResetAsync(SampleOptions.DelayPath);

        // Assert
        var state = await StateAsync();
        state.IsStored.Should().BeFalse();
        Host.Options<SampleOptions>().Delay.Should().Be("250");
        await Other.WaitForOptionsAsync<SampleOptions>(options => options.Delay == "250", Ct);
    }

    [Fact]
    public async Task Given_The_Configured_Value_Nothing_Is_Stored()
    {
        // Act
        var result = await ChangeAsync(SampleOptions.DelayPath, "250");

        // Assert
        var state = await StateAsync();
        result.Outcome.Should().Be(SettingOutcome.Unchanged);
        state.IsStored.Should().BeFalse();
    }

    [Theory]
    [InlineData(nameof(SampleOptions.Enabled), "False", "false", SettingKind.Switch, "true")]
    [InlineData(nameof(SampleOptions.Count), " 007 ", "7", SettingKind.Number, "5")]
    [InlineData(nameof(SampleOptions.Ratio), "0.250", "0.25", SettingKind.Number, "0.5")]
    [InlineData(nameof(SampleOptions.Mode), "ondemand", "OnDemand", SettingKind.Choice, "Always")]
    [InlineData(nameof(SampleOptions.Url), "https://new.example/", "https://new.example/", SettingKind.Text,
        "https://sample.example/")]
    public async Task Given_A_Setting_Of_Any_Kind_It_Comes_Back_As_It_Was_Stored(
        string name, string entered, string stored, SettingKind kind, string configured)
    {
        // Act
        var result = await ChangeAsync($"{SampleOptions.Section}:{name}", entered);

        // Assert
        var state = await SettingAsync(name);
        result.Outcome.Should().Be(SettingOutcome.Saved);
        state.Kind.Should().Be(kind);
        state.Value.Should().Be(stored);
        state.Configured.Should().Be(configured);
        state.IsChanged.Should().BeTrue();
    }

    [Fact]
    public async Task Given_Settings_Of_Every_Kind_The_Options_Hold_Their_Values()
    {
        // Act
        await SaveAsync(new Dictionary<string, string?>
        {
            [nameof(SampleOptions.Enabled)] = "false",
            [nameof(SampleOptions.Count)] = "7",
            [nameof(SampleOptions.Ratio)] = "0.25",
            [nameof(SampleOptions.Mode)] = "OnDemand"
        });

        // Assert
        var options = Host.Options<SampleOptions>();
        options.Enabled.Should().BeFalse();
        options.Count.Should().Be(7);
        options.Ratio.Should().Be(0.25);
        options.Mode.Should().Be(SampleMode.OnDemand);
    }

    [Theory]
    [InlineData(nameof(SampleOptions.Enabled), "True")]
    [InlineData(nameof(SampleOptions.Count), "05")]
    [InlineData(nameof(SampleOptions.Ratio), "0.50")]
    [InlineData(nameof(SampleOptions.Mode), "always")]
    public async Task Given_The_Configured_Value_Written_Another_Way_Nothing_Is_Stored(string name, string entered)
    {
        // Act
        var result = await ChangeAsync($"{SampleOptions.Section}:{name}", entered);

        // Assert
        var state = await SettingAsync(name);
        result.Outcome.Should().Be(SettingOutcome.Unchanged);
        state.IsChanged.Should().BeFalse();
    }

    [Theory]
    [InlineData(nameof(SampleOptions.Enabled), "maybe", "Enabled must be true or false.")]
    [InlineData(nameof(SampleOptions.Count), "many", "Count must be a whole number.")]
    [InlineData(nameof(SampleOptions.Count), "", "Count must be a whole number.")]
    [InlineData(nameof(SampleOptions.Count), "1.5", "Count must be a whole number.")]
    [InlineData(nameof(SampleOptions.Count), "99999999999", "Count is too large.")]
    [InlineData(nameof(SampleOptions.Ratio), "0,5", "Ratio must be a number, with a point before the decimals.")]
    [InlineData(nameof(SampleOptions.Mode), "Sometimes", "Mode must be one of Always, OnDemand.")]
    [InlineData(nameof(SampleOptions.Mode), "7", "Mode must be one of Always, OnDemand.")]
    public async Task Given_A_Value_The_Setting_Cannot_Hold_Its_Field_Says_What_It_Takes(
        string name, string entered, string message)
    {
        // Act
        var result = await ChangeAsync($"{SampleOptions.Section}:{name}", entered);

        // Assert
        result.Outcome.Should().Be(SettingOutcome.Refused);
        result.Failures.Should().Equal(new SettingFailure(name, message));
    }

    [Fact]
    public async Task The_State_Says_Who_Changed_It()
    {
        // Act
        await ChangeAsync(SampleOptions.DelayPath, Delay);

        // Assert
        var state = await StateAsync();
        state.ChangedBy.Should().Be(Settings.Administrator);
        state.Settings.Single(setting => setting.Setting.Name == nameof(SampleOptions.Delay)).Value.Should().Be(Delay);
    }

    private async Task<SettingState> SettingAsync(string name)
    {
        var state = await StateAsync();
        return state.Settings.Single(setting => setting.Setting.Name == name);
    }
}
