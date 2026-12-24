namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>A section's options as both the startup and a change build and check them.</summary>
public interface IRuntimeSection
{
    SettingsSection Definition { get; }

    /// <summary>The bootstrap settings with these overrides over them, the newest first; changes nothing.</summary>
    SectionComposition Compose(IReadOnlyList<SettingOverride> overrides);

    /// <summary>Puts the overrides in force and returns what became of them.</summary>
    SectionComposition Apply(IReadOnlyList<SettingOverride> overrides);

    /// <summary>Makes every `IOptionsMonitor` of the section read its options again.</summary>
    void NotifyChanged();
}
