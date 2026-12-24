using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Settings;

/// <summary>
/// Decides what a change of the stored overrides comes to, composing the section exactly as the next load will, so
/// what is saved is what gets into force.
/// </summary>
public sealed class SettingDecisions(SettingsCatalog catalog, SettingSecrets secrets)
{
    public SettingDecision Change(SettingDefinition setting, string text, SettingOverrides stored)
    {
        var before = ReadableOverrides.Of(stored, secrets);
        var after = before.With(setting.Path, text);
        var section = SectionOf(setting);
        var composition = section.Compose(after);
        var problems = NewProblemsOf(composition, section.Compose(before.Items), setting.Path);
        if (problems.Count > 0) return SettingDecision.Refuse(problems);

        // The text as the setting reads it back, so 007 is stored as 7
        var newValue = setting.Read(composition.Options);
        var isSecret = setting.IsSecret;
        if (!isSecret && newValue == StoredOrDefaultOf(setting, stored)) return SettingDecision.Nothing;

        return SettingDecision.Append(new SettingChanged(
            Path: setting.Path,
            OldValue: OldValueOf(setting, stored, before),
            NewValue: isSecret ? secrets.Protect(newValue) : newValue,
            IsSecret: isSecret));
    }

    public SettingDecision Reset(SettingDefinition setting, SettingOverrides stored)
    {
        if (stored.OverrideOf(setting.Path) is null) return SettingDecision.Nothing;

        var before = ReadableOverrides.Of(stored, secrets);
        var after = before.Without(setting.Path);
        var section = SectionOf(setting);
        var composition = section.Compose(after);
        var problems = NewProblemsOf(composition, section.Compose(before.Items), setting.Path);
        if (problems.Count > 0) return SettingDecision.Refuse(problems);

        return SettingDecision.Append(new SettingReset(
            Path: setting.Path,
            OldValue: OldValueOf(setting, stored, before),
            NewValue: setting.IsSecret ? null : setting.Read(composition.Options),
            IsSecret: setting.IsSecret));
    }

    // A change may cost neither its own value nor another setting's; one refused before is no reason
    private static IReadOnlyList<string> NewProblemsOf(
        SectionComposition after, SectionComposition before, string path) =>
    [
        .. after.Refused
            .Where(refused => refused.Key == path || !before.Refused.ContainsKey(refused.Key))
            .SelectMany(refused => refused.Value)
            .Distinct()
    ];

    private string StoredOrDefaultOf(SettingDefinition setting, SettingOverrides stored) =>
        stored.OverrideOf(setting.Path)?.Value ?? DefaultOf(setting);

    // Null for a secret, and for a setting that was one when the value was stored
    private string? OldValueOf(SettingDefinition setting, SettingOverrides stored, ReadableOverrides before)
    {
        if (setting.IsSecret || stored.OverrideOf(setting.Path) is { IsSecret: true }) return null;

        var composition = SectionOf(setting).Compose(before.Items);
        return setting.Read(composition.Options);
    }

    public string DefaultOf(SettingDefinition setting)
    {
        var bootstrap = SectionOf(setting).Compose([]);
        return setting.Read(bootstrap.Options);
    }

    private IRuntimeSection SectionOf(SettingDefinition setting) => catalog.FindSection(setting.Path)!;
}
