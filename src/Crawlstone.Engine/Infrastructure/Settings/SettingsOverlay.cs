namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>Puts the dashboard's overrides in force on this instance.</summary>
public sealed class SettingsOverlay(IEnumerable<IRuntimeSection> sections, ILogger<SettingsOverlay> logger)
{
    private readonly Dictionary<IRuntimeSection, IReadOnlyList<SettingOverride>> _applied = [];

    /// <summary>
    /// Replaces the overrides, the newest first, and tells the monitors of each section whose settings changed.
    /// Returns why it refused any, by path. One call at a time.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> Apply(IReadOnlyList<SettingOverride> overrides)
    {
        var refused = new Dictionary<string, IReadOnlyList<string>>();
        var changed = new List<IRuntimeSection>();

        foreach (var section in sections)
        {
            var composition = section.Apply(overrides);
            if (HasChanged(section, composition.Accepted)) changed.Add(section);

            _applied[section] = composition.Accepted;
            foreach (var (path, problems) in composition.Refused)
            {
                refused[path] = problems;
            }
        }

        // Only once every section has its overrides, so a listener that reads two of them sees one state
        changed.ForEach(Notify);

        return refused;
    }

    private bool HasChanged(IRuntimeSection section, IReadOnlyList<SettingOverride> accepted)
    {
        var before = _applied.GetValueOrDefault(section, []);

        return !TextsOf(before).SetEquals(TextsOf(accepted));
    }

    private static HashSet<(string Path, string Text)> TextsOf(IReadOnlyList<SettingOverride> overrides) =>
        [.. overrides.Select(item => (item.Path, item.Text))];

    private void Notify(IRuntimeSection section)
    {
        try
        {
            section.NotifyChanged();
        }
        catch (Exception exception)
        {
            // The settings are in force; one listener that fails must not keep the other sections from theirs
            logger.LogError(exception, "A listener of the settings {Section} failed", section.Definition.Name);
        }
    }
}
