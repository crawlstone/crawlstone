using Crawlstone.Engine.Features.Settings;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Tests.Features.Proxies.Support;
using Crawlstone.Engine.Tests.Security.Secrets.Support;
using Npgsql;

namespace Crawlstone.Engine.Tests.Security.Secrets;

public class SettingSecrecyTests(SecrecyFixture fixture) : SecrecyTestBase(fixture)
{
    // A new one is among them without a word here
    public static TheoryData<string> SecretSettings { get; } =
    [
        .. typeof(RuntimeSettingsAttribute).Assembly
            .GetTypes()
            .Where(type => type.IsDefined(typeof(RuntimeSettingsAttribute), inherit: false))
            .SelectMany(type => SettingsSection.Of(type).Settings)
            .Where(setting => setting.IsSecret)
            .Select(setting => setting.Path)
    ];

    [Theory]
    [MemberData(nameof(SecretSettings))]
    public async Task Given_A_Secret_Setting_Set_Refused_And_Reset_No_Log_Span_Or_Table_Holds_It(string path)
    {
        // Arrange
        var settings = Service<RuntimeSettings>();
        var spaced = $"{Secrets.Setting} {Secrets.Setting}";

        // Act
        var changed = await settings.ChangeAsync(path, Secrets.Setting, settings.Get(path).Version, Member, Ct);
        var refused = await settings.ChangeAsync(path, spaced, settings.Get(path).Version, Member, Ct);
        await settings.ResetAsync(path, settings.Get(path).Version, Member, Ct);
        var rows = await DatabaseText.WithAsync(Service<NpgsqlDataSource>(), [Secrets.Setting], Ct);

        // Assert
        rows.Should().BeEmpty();
        Leaks.Should().BeEmpty();
        changed.Outcome.Should().Be(SettingOutcome.Saved);
        refused.Outcome.Should().Be(SettingOutcome.Refused);
        string.Join(' ', refused.Problems).Should().NotContain(Secrets.Setting);
    }
}
