using Crawlstone.Engine.Settings;
using Crawlstone.Engine.Settings.Results;
using Crawlstone.Engine.Tests.Infrastructure.Settings.Support;
using Crawlstone.Engine.Tests.Settings.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Settings.Changes;

// A secret nobody can read here goes to no address its owner didn't enter it for
public class MovedSecretTests(SettingsFixture fixture) : SettingsTestBase(fixture)
{
    private const string NewUrl = "https://new.example/";

    private static readonly SettingFailure Asked =
        new(nameof(SampleOptions.ApiKey), "Enter it again, since it goes to another address now.");

    private readonly SettingsFixture _fixture = fixture;

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Given_A_Stored_Secret_A_New_Address_Asks_For_It(string? entered)
    {
        // Arrange
        await ChangeAsync(SampleOptions.ApiKeyPath, Settings.Secret);

        // Act
        var result = entered is null
            ? await ChangeAsync(SampleOptions.UrlPath, NewUrl)
            : await SaveAsync(Both(NewUrl, entered));

        // Assert
        result.Failures.Should().Equal(Asked);
        Host.Options<SampleOptions>().Url.Should().NotBe(NewUrl);
    }

    [Fact]
    public async Task Given_The_Secret_Entered_Along_The_New_Address_Is_Saved()
    {
        // Arrange
        await ChangeAsync(SampleOptions.ApiKeyPath, Settings.Secret);

        // Act
        var result = await SaveAsync(Both(NewUrl, Settings.Secret));

        // Assert
        result.Outcome.Should().Be(SettingOutcome.Saved);
        Host.Options<SampleOptions>().Url.Should().Be(NewUrl);
    }

    [Fact]
    public async Task Given_An_Address_Cleared_First_The_New_One_Asks_For_The_Secret()
    {
        // Arrange
        await ChangeAsync(SampleOptions.ApiKeyPath, Settings.Secret);
        var cleared = await ChangeAsync(SampleOptions.UrlPath, "");

        // Act
        var result = await ChangeAsync(SampleOptions.UrlPath, NewUrl);

        // Assert
        cleared.Outcome.Should().Be(SettingOutcome.Saved);
        result.Failures.Should().Equal(Asked);
    }

    [Fact]
    public async Task Given_A_Moved_Secret_Another_Change_Does_Not_Ask_For_It()
    {
        // Arrange
        await SaveAsync(Both(NewUrl, Settings.Secret));

        // Act
        var result = await ChangeAsync(SampleOptions.DelayPath, $"{Settings.Delay.Default}");

        // Assert
        result.Outcome.Should().Be(SettingOutcome.Saved);
    }

    [Fact]
    public async Task Given_A_Configured_Secret_It_Stays_With_The_Configured_Address()
    {
        // Arrange
        await using var instance = await _fixture.StartInstanceAsync(builder =>
            builder.UseSetting(SampleOptions.ApiKeyPath, Settings.Secret));

        // Act
        var moved = await SaveOnAsync(instance, new() { [nameof(SampleOptions.Url)] = NewUrl });
        var replaced = await SaveOnAsync(instance, Both(NewUrl, Settings.Secret.Updated));
        var secretReset = await SaveOnAsync(instance, new() { [nameof(SampleOptions.ApiKey)] = null });
        var allReset = await SaveOnAsync(instance, Both(null, null));

        // Assert
        moved.Failures.Should().Equal(Asked);
        replaced.Outcome.Should().Be(SettingOutcome.Saved);
        secretReset.Failures.Should().Equal(Asked);
        allReset.Outcome.Should().Be(SettingOutcome.Saved);
        instance.Options<SampleOptions>().ApiKey.Should().Be(Settings.Secret.Default);
    }

    private static Dictionary<string, string?> Both(string? url, string? apiKey) =>
        new()
        {
            [nameof(SampleOptions.Url)] = url,
            [nameof(SampleOptions.ApiKey)] = apiKey
        };

    private async Task<SaveResult> SaveOnAsync(IAlbaHost instance, Dictionary<string, string?> values)
    {
        MomentPasses();
        var state = await StateOnAsync(instance);
        var editor = instance.Services.GetRequiredService<ISettingsEditor>();

        return await editor.SaveAsync(SampleOptions.Editable, values, state.Revision, Administrator, Ct);
    }
}
