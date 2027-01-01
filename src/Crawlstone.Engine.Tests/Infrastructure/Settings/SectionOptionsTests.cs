using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Tests.Jobs.Support;

namespace Crawlstone.Engine.Tests.Infrastructure.Settings;

// Every setting the Engine lets the dashboard edit
public class SectionOptionsTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    private IReadOnlyList<ISectionOptions> All => [.. Service<IEnumerable<ISectionOptions>>()];

    [Fact]
    public void Every_Section_Can_Be_Edited()
    {
        // Act
        var keys = All.Select(options => options.Section.Key).Distinct();

        // Assert
        keys.Should().BeEquivalentTo(
            "Fetch", "Browser", "Proxies", "Cache", "Content", "Llm", "Search", "SearXng", "Brave", "Serper",
            "Litescrape", "Jobs", "Limits", "Webhooks", "Retention");
    }

    [Fact]
    public void Every_Setting_Has_Words_And_A_Kind_And_A_Default_Written_As_It_Is_Stored()
    {
        // Act
        var violations = All
            .SelectMany(options => options.Section.Settings
                .Where(setting => !IsWhole(options, setting))
                .Select(options.Section.PathOf))
            .ToList();

        // Assert
        violations.Should().BeEmpty();
    }

    [Fact]
    public void Every_Default_Passes_Its_Validator()
    {
        // Act
        var failures = All.SelectMany(options => options.Check(DefaultsOf(options)));

        // Assert
        failures.Should().BeEmpty();
    }

    [Fact]
    public void Every_Choice_Is_Offered_Once_Under_Words_Of_Its_Own()
    {
        // Arrange
        var choices = All
            .SelectMany(options => options.Section.Settings
                .Where(setting => options.KindOf(setting) is SettingKind.Choice)
                .Select(setting => (Options: options, Setting: setting)))
            .ToList();

        // Act
        var wrong = choices
            .Where(entry => !IsComplete(entry.Options, entry.Setting))
            .Select(entry => entry.Setting.Label);

        // Assert
        choices.Should().NotBeEmpty();
        wrong.Should().BeEmpty();
    }

    private static bool IsWhole(ISectionOptions options, EditableSetting setting)
    {
        var value = options.DefaultOf(setting);
        var hasWords = setting.Label.Length > 0 && setting.Help.EndsWith('.');
        var isSecret = options.KindOf(setting) is SettingKind.Secret;

        return hasWords && isSecret == setting.IsSecret && options.Normalize(setting, value) == value;
    }

    // The enum's names, which the message for a value it doesn't know lists
    private static bool IsComplete(ISectionOptions options, EditableSetting setting)
    {
        var unknown = new Dictionary<string, string?>
        {
            [options.Section.PathOf(setting)] = "-"
        };

        var names = string.Join(", ", setting.Choices.Select(choice => choice.Value));
        var labels = setting.Choices.Select(choice => choice.Label).Distinct();
        var message = options.Check(unknown)[0].ErrorMessage;

        return message.EndsWith($"must be one of {names}.") && labels.Count() == setting.Choices.Count;
    }

    private static Dictionary<string, string?> DefaultsOf(ISectionOptions options) =>
        options.Section.Settings.ToDictionary(options.Section.PathOf, setting => (string?)options.DefaultOf(setting));
}
