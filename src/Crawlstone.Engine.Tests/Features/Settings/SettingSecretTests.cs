using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Infrastructure.Live;
using Crawlstone.Engine.Tests.Features.Settings.Support;
using Crawlstone.Engine.Tests.Infrastructure.Settings.Support;
using Crawlstone.Engine.Tests.Security.Secrets.Support;
using Marten;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Crawlstone.Engine.Tests.Features.Settings;

public class SettingSecretTests(SettingsFixture fixture) : SettingsTestBase(fixture)
{
    [Fact]
    public async Task A_Changed_Secret_Applies_On_Every_Instance()
    {
        // Act
        await ChangeAsync(SampleOptions.ApiKeyPath, Settings.Secret);

        // Assert
        Host.Options<SampleOptions>().Provider.ApiKey.Should().Be(Settings.Secret.Default);
        await Other.WaitForOptionsAsync<SampleOptions>(options => options.Provider.ApiKey == Settings.Secret, Ct);
    }

    [Fact]
    public async Task The_State_Says_Only_That_It_Is_Set()
    {
        // Act
        var result = await ChangeAsync(SampleOptions.ApiKeyPath, Settings.Secret);

        // Assert
        result.State.IsSet.Should().BeTrue();
        result.State.Value.Should().BeNull();
        result.State.Default.Should().BeNull();
        result.State.HasDefault.Should().BeFalse();
        result.ToString().Should().NotContain(Settings.Secret.Default);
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
        rows.Should().Contain(SampleOptions.Name);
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
    public async Task Neither_The_Log_Nor_The_Configuration_Of_An_Instance_Holds_It()
    {
        // Arrange
        using var recorder = new FullLog();
        await using var instance = await StartInstanceAsync(recorder);
        var runtime = instance.Services.GetRequiredService<RuntimeSettings>();
        var configuration = (IConfigurationRoot)instance.Services.GetRequiredService<IConfiguration>();
        var version = runtime.Get(SampleOptions.ApiKeyPath).Version;

        // Act
        await runtime.ChangeAsync(SampleOptions.ApiKeyPath, Settings.Secret, version, Administrator, Ct);

        // Assert
        instance.Options<SampleOptions>().Provider.ApiKey.Should().Be(Settings.Secret.Default);
        configuration.GetDebugView().Should().NotContain(Settings.Secret.Default);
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
        result.Problems.Should().Equal("The key *** is not accepted.");
    }

    [Fact]
    public async Task Given_A_Lost_Key_The_App_Starts_Says_So_And_Asks_For_It_Again()
    {
        // Arrange
        using var recorder = new FullLog();
        await GivenStored(SampleOptions.ApiKeyPath, ProtectedWithALostKey(), isSecret: true);
        await GivenStored(SampleOptions.DelayPath, $"{Settings.Delay.Default}");

        // Act
        await using var instance = await StartInstanceAsync(recorder);
        var state = instance.Services.GetRequiredService<RuntimeSettings>().Get(SampleOptions.ApiKeyPath);

        // Assert
        state.IsSet.Should().BeFalse();
        state.Problem.Should().Be(SettingProblem.MustBeEnteredAgain);
        instance.Options<SampleOptions>().DelayMs.Should().Be(Settings.Delay.Default);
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
        var result = await ChangeAsync(SampleOptions.ApiKeyPath, Settings.Secret);

        // Assert
        result.State.IsSet.Should().BeTrue();
        result.State.Problem.Should().BeNull();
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
