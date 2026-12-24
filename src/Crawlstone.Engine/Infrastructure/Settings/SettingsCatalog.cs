namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>Every runtime setting there is, for the settings page, the audit log and the tests.</summary>
public sealed class SettingsCatalog
{
    private readonly Dictionary<string, IRuntimeSection> _sections;

    public SettingsCatalog(IEnumerable<IRuntimeSection> sections)
    {
        _sections = sections.ToDictionary(section => section.Definition.Name, StringComparer.Ordinal);

        Sections =
        [
            .. _sections.Values
                .Select(section => section.Definition)
                .OrderBy(section => section.Order)
                .ThenBy(section => section.Name, StringComparer.Ordinal)
        ];
    }

    public IReadOnlyList<SettingsSection> Sections { get; }

    /// <summary>The setting under this path, or null when this release has none.</summary>
    public SettingDefinition? Find(string path) => FindSection(path)?.Definition.Find(path);

    /// <summary>The section that builds the options the path belongs to.</summary>
    public IRuntimeSection? FindSection(string path) => _sections.GetValueOrDefault(path.Split(':')[0]);
}
