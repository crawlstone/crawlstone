using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Settings.Storage;
using FluentValidation.Results;

namespace Crawlstone.Engine.Settings.Changes;

/// <summary>
/// Puts stored values over the configured ones and checks them before anything is published.
/// </summary>
public sealed class SettingsComposer(
    IConfiguration configuration, StoredConfigurationProvider published, IEnumerable<ISectionOptions> options,
    SettingSecrets secrets)
{
    /// <summary>
    /// Reads the section's stored values, decrypted and checked.
    /// </summary>
    public StoredSection Read(EditableSection section, SettingOverrides stored)
    {
        var values = new Dictionary<string, string>();
        var unreadable = new List<string>();

        foreach (var setting in section.Settings)
        {
            var path = section.PathOf(setting);
            if (stored.OverrideOf(path) is not { Value: { } text } entry) continue;

            if (entry.IsSecret) text = secrets.Unprotect(text);

            if (text is null) unreadable.Add(path);
            else values.Add(path, text);
        }

        var isComplete = values.Count > 0 && unreadable.Count == 0;

        return new StoredSection(section, values, unreadable)
        {
            Refusals = isComplete ? [.. Check(section, values).Select(failure => failure.ErrorMessage)] : []
        };
    }

    public IReadOnlyList<ValidationFailure> Check(EditableSection section, IReadOnlyDictionary<string, string> values)
    {
        var candidate = configuration
            .GetSection(section.Key)
            .AsEnumerable()
            .Select(entry => KeyValuePair.Create(entry.Key, ConfiguredAt(entry.Key)))
            .Where(entry => entry.Value is not null)
            .ToDictionary(StringComparer.OrdinalIgnoreCase);

        foreach (var (path, value) in values)
        {
            candidate[path] = value;
        }

        var failures = OptionsOf(section).Check(candidate);
        foreach (var failure in failures)
        {
            failure.ErrorMessage = WithoutSecrets(section, candidate, failure.ErrorMessage);
        }

        return failures;
    }

    // A careless validator may quote the value it refuses, and its message reaches the log and the dashboard
    private static string WithoutSecrets(
        EditableSection section, Dictionary<string, string?> candidate, string message) =>
        section.Settings
            .Where(setting => setting.IsSecret)
            .Select(setting => candidate.GetValueOrDefault(section.PathOf(setting)))
            .Where(secret => !string.IsNullOrEmpty(secret))
            .Aggregate(message, (text, secret) => text.Replace(secret!, "***"));

    /// <summary>
    /// The value that applies without a stored one: the configured one, or else the options' own.
    /// </summary>
    public string DefaultOf(EditableSection section, EditableSetting setting) =>
        ConfiguredAt(section.PathOf(setting)) is { } configured
            ? Normalize(section, setting, configured)
            : OptionsOf(section).DefaultOf(setting);

    /// <summary>
    /// The value as it is stored, or as it came when the setting can't hold it, which <see cref="Check"/> refuses.
    /// </summary>
    public string Normalize(EditableSection section, EditableSetting setting, string text) =>
        OptionsOf(section).Normalize(setting, text) ?? text;

    public SettingKind KindOf(EditableSection section, EditableSetting setting) => OptionsOf(section).KindOf(setting);

    private ISectionOptions OptionsOf(EditableSection section) => options.Single(item => item.Section == section);

    // From every source but the stored one, the last of which wins
    private string? ConfiguredAt(string key)
    {
        foreach (var provider in ((IConfigurationRoot)configuration).Providers.Reverse())
        {
            if (provider != published && provider.TryGet(key, out var value)) return value;
        }

        return null;
    }
}
