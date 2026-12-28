using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Settings;
using Crawlstone.Engine.Settings.Results;
using Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;
using Crawlstone.Engine.Tests.Proxies.Support;
using Npgsql;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Secrets;

public class SettingSecrecyTests(SecrecyFixture fixture) : SecrecyTestBase(fixture)
{
    [Fact]
    public async Task Given_Every_Secret_Setting_Set_Refused_And_Reset_No_Log_Span_Or_Table_Holds_It()
    {
        // Arrange
        var secrets = Service<ISettingsEditor>().Sections
            .SelectMany(section => section.Settings
                .Where(setting => setting.IsSecret)
                .Select(setting => (Section: section, setting.Name)))
            .ToList();

        var results = new List<(SaveResult Changed, SaveResult Refused)>();

        // Act
        foreach (var (section, name) in secrets)
        {
            var changed = await SaveAsync(section, name, Secrets.Setting);
            var refused = await SaveAsync(section, name, $"{Secrets.Setting} {Secrets.Setting}");
            await SaveAsync(section, name, null);
            results.Add((changed, refused));
        }

        var rows = await DatabaseText.WithAsync(Service<NpgsqlDataSource>(), [Secrets.Setting], Ct);

        // Assert
        rows.Should().BeEmpty();
        Leaks.Should().BeEmpty();
        results.Should().HaveCountGreaterThan(1);
        results.Should().OnlyContain(result => result.Changed.Outcome == SettingOutcome.Saved);
        results.Should().OnlyContain(result => result.Refused.Outcome == SettingOutcome.Refused);
        results
            .SelectMany(result => result.Refused.Failures)
            .Should().NotContain(failure => failure.Message.Contains(Secrets.Setting));
    }

    private async Task<SaveResult> SaveAsync(EditableSection section, string name, string? value)
    {
        var editor = Service<ISettingsEditor>();
        var state = await editor.ReadAsync(section, Ct);
        var values = new Dictionary<string, string?>
        {
            [name] = value
        };

        return await editor.SaveAsync(section, values, state.Revision, Member, Ct);
    }
}
