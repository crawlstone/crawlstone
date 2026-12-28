using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Engine.Settings.Changes;
using Crawlstone.Engine.Settings.Events;
using Crawlstone.Engine.Settings.Results;
using Crawlstone.Engine.Settings.Storage;
using Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;
using Crawlstone.Engine.Tests.Infrastructure.Settings.Support;
using Crawlstone.Engine.Tests.Settings.Support;
using Marten;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Crawlstone.Engine.Tests.Settings.Storage;

public class SettingSecretTests(SettingsFixture fixture) : SettingsTestBase(fixture)
{
    [Fact]
    public async Task A_Changed_Secret_Applies_On_Every_Instance()
    {
        // Act
        await ChangeAsync(SampleOptions.ApiKeyPath, Settings.Secret);

        // Assert
        Host.Options<SampleOptions>().ApiKey.Should().Be(Settings.Secret.Default);
        await Other.WaitForOptionsAsync<SampleOptions>(options => options.ApiKey == Settings.Secret, Ct);
    }

    [Fact]
    public async Task The_State_Says_Only_That_It_Is_Set()
    {
        // Arrange
        await ChangeAsync(SampleOptions.ApiKeyPath, Settings.Secret);

        // Act
        var state = await StateAsync();

        // Assert
        var secret = state.Settings.Single(setting => setting.Setting.IsSecret);
        secret.IsSet.Should().BeTrue();
        secret.Value.Should().BeNull();
    }

    [Theory]
    [InlineData("mt_events")]
    [InlineData("mt_doc_settingoverrides")]
    [InlineData("mt_doc_auditentry")]
    public async Task No_Table_Holds_It_In_Clear(string table)
    {
        // Arrange
        await ChangeAsync(SampleOptions.ApiKeyPath, Settings.Secret);
        await ChangeAsync(SampleOptions.ApiKeyPath, Settings.Secret.Updated);
        await ResetAsync(SampleOptions.ApiKeyPath);

        // Act
        var rows = await ReadTableAsync(table);

        // Assert
        rows.Should().Contain(SampleOptions.Section);
        rows.Should().NotContainAny(SecretForms.Of(Settings.Secret.Default));
        rows.Should().NotContainAny(SecretForms.Of(Settings.Secret.Updated));
    }

    [Fact]
    public async Task The_Event_Leaves_The_Old_One_Out()
    {
        // Arrange
        await ChangeAsync(SampleOptions.ApiKeyPath, Settings.Secret);

        // Act
        await ChangeAsync(SampleOptions.ApiKeyPath, Settings.Secret.Updated);

        // Assert
        var changed = await LastEventAsync();
        changed.Data.Should().BeOfType<SettingChanged>();
        ((SettingChanged)changed.Data).OldValue.Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Planted_Secret_The_Look_At_The_Log_Of_An_Instance_Finds_It()
    {
        // Arrange
        using var recorder = new FullLog();
        await using var instance = await StartInstanceAsync(recorder);

        // Act
        var planted = instance.Services.PlantInLog(Settings.Secret.Default);

        // Assert
        recorder.Text.Should().ContainAll(planted);
    }

    [Fact]
    public async Task The_Log_Of_An_Instance_Does_Not_Hold_It()
    {
        // Arrange
        using var recorder = new FullLog();
        await using var instance = await StartInstanceAsync(recorder);
        await ChangeAsync(SampleOptions.ApiKeyPath, Settings.Secret);

        // Act
        await instance.Services.GetRequiredService<StoredSettings>().ReloadAsync(Ct);

        // Assert
        instance.Options<SampleOptions>().ApiKey.Should().Be(Settings.Secret.Default);
        recorder.Text.Should().Contain("of the settings");
        recorder.Text.Should().NotContain(Settings.Secret.Default);
    }

    [Fact]
    public async Task Given_A_Validator_That_Quotes_It_The_Problem_Does_Not()
    {
        // Act
        var result = await ChangeAsync(SampleOptions.ApiKeyPath, Settings.Secret.Invalid);

        // Assert
        result.Outcome.Should().Be(SettingOutcome.Refused);
        result.Failures.Should().Equal(new SettingFailure(nameof(SampleOptions.ApiKey), "The key *** is not accepted."));
    }

    [Fact]
    public async Task Given_A_Lost_Key_The_App_Starts_On_The_Configured_Section_And_Says_So()
    {
        // Arrange
        using var recorder = new FullLog();
        await GivenStored(SampleOptions.ApiKeyPath, ProtectedWithALostKey(), isSecret: true);
        await GivenStored(SampleOptions.DelayPath, $"{Settings.Delay.Default}");

        // Act
        await using var instance = await StartInstanceAsync(recorder);
        var state = await StateOnAsync(instance);

        // Assert
        state.Settings.Single(setting => setting.Setting.IsSecret).IsSet.Should().BeFalse();
        state.Problem.Should().Be(SettingProblem.MustBeEnteredAgain);
        instance.Options<SampleOptions>().Delay.Should().Be("250");
        recorder.Lines.Should().ContainSingle(line =>
            line.StartsWith("Error ") && line.Contains($"The secret setting {SampleOptions.ApiKeyPath} cannot be decrypted"));
    }

    [Fact]
    public async Task Given_A_Lost_Key_Entering_It_Again_Clears_The_Problem()
    {
        // Arrange
        await GivenStored(SampleOptions.ApiKeyPath, ProtectedWithALostKey(), isSecret: true);
        await Host.Services.GetRequiredService<StoredSettings>().ReloadAsync(Ct);

        // Act
        await ChangeAsync(SampleOptions.ApiKeyPath, Settings.Secret);

        // Assert
        var state = await StateAsync();
        state.Problem.Should().BeNull();
        Host.Options<SampleOptions>().ApiKey.Should().Be(Settings.Secret.Default);
    }

    [Fact]
    public async Task Given_Only_A_Space_The_Stored_Secret_Stays()
    {
        // Arrange
        await ChangeAsync(SampleOptions.ApiKeyPath, Settings.Secret);

        // Act
        var result = await ChangeAsync(SampleOptions.ApiKeyPath, " ");

        // Assert
        result.Outcome.Should().Be(SettingOutcome.Unchanged);
        Host.Options<SampleOptions>().ApiKey.Should().Be(Settings.Secret.Default);
    }

    [Fact]
    public async Task Given_A_Lost_Key_Another_Change_Asks_For_The_Secret()
    {
        // Arrange
        await GivenStored(SampleOptions.ApiKeyPath, ProtectedWithALostKey(), isSecret: true);

        // Act
        var result = await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Default}");

        // Assert
        result.Outcome.Should().Be(SettingOutcome.Refused);
        result.Failures.Should().ContainSingle(failure => failure.Name == nameof(SampleOptions.ApiKey));
    }

    [Fact]
    public async Task Given_A_Lost_Key_The_Next_Reloads_Announce_Nothing()
    {
        // Arrange
        var updates = new List<LiveUpdate>();
        var settings = Host.Services.GetRequiredService<StoredSettings>();
        await GivenStored(SampleOptions.ApiKeyPath, ProtectedWithALostKey(), isSecret: true);
        await settings.ReloadAsync(Ct);

        using var subscription = Host.Services
            .GetRequiredService<ILiveFeed>()
            .Subscribe(LiveTopics.Settings, update =>
            {
                updates.Add(update);
                return Task.CompletedTask;
            });

        // Act
        await settings.ReloadAsync(Ct);

        // Assert
        updates.Should().BeEmpty();
    }

    private string ProtectedWithALostKey() =>
        new SettingSecrets(new EphemeralDataProtectionProvider()).Protect(Settings.Secret);

    private async Task<string> ReadTableAsync(string table)
    {
        await using var command = Host.Services
            .GetRequiredService<NpgsqlDataSource>()
            .CreateCommand($"select string_agg(t::text, ' ') from {table} t");

        return (string)(await command.ExecuteScalarAsync(Ct))!;
    }
}
