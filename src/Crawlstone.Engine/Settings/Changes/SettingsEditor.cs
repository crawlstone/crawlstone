using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Settings.Events;
using Crawlstone.Engine.Settings.Results;
using Crawlstone.Engine.Settings.Storage;

namespace Crawlstone.Engine.Settings.Changes;

// No Wolverine command, since a queue or dead letter would store a secret in clear
public sealed class SettingsEditor(
    IEnumerable<EditableSection> sections, SettingsComposer composer, SettingsStorage storage, SettingSecrets secrets,
    StoredSettings settings, ILogger<SettingsEditor> logger)
    : ISettingsEditor
{
    private const string LostSecret = "Crawlstone can't read the stored one. Enter it again.";

    private const string MovedSecret = "Enter it again, since it goes to another address now.";

    public IReadOnlyList<EditableSection> Sections { get; } = [.. sections];

    public async Task<SectionState> ReadAsync(EditableSection section, CancellationToken cancellationToken)
    {
        var stored = await storage.LoadAsync(cancellationToken);
        var values = composer.Read(section, stored);
        var last = LastChangeOf(section, stored);

        return new(section, last?.Version ?? 0, [.. section.Settings.Select(StateOf)])
        {
            IsStored = values.Values.Count + values.Unreadable.Count > 0,
            Problem = values.Problem,
            ChangedAt = last?.ChangedAt,
            ChangedBy = last?.ChangedBy
        };

        SettingState StateOf(EditableSetting setting)
        {
            var path = section.PathOf(setting);
            var configured = composer.DefaultOf(section, setting);
            var value = values.Values.GetValueOrDefault(path) ?? configured;
            var isUnreadable = values.Unreadable.Contains(path);

            return new(setting, setting.IsSecret ? null : value, IsSet: value.Length > 0 && !isUnreadable)
            {
                Kind = composer.KindOf(section, setting),
                Configured = setting.IsSecret ? null : configured,
                IsChanged = isUnreadable || value != configured
            };
        }
    }

    public async Task<SaveResult> SaveAsync(
        EditableSection section, IReadOnlyDictionary<string, string?> values, int expectedRevision, Caller by,
        CancellationToken cancellationToken)
    {
        var result = await StoreAsync(section, values, expectedRevision, by, cancellationToken);
        if (result.Outcome is SettingOutcome.Saved) await ReloadAsync();

        return result;
    }

    // Checked and saved under the session's lock, which no listener may run under, so no reload belongs in here
    private async Task<SaveResult> StoreAsync(
        EditableSection section, IReadOnlyDictionary<string, string?> values, int expectedRevision, Caller by,
        CancellationToken cancellationToken)
    {
        await using var session = await storage.OpenChangeAsync(by.Name, cancellationToken);
        var stored = await storage.LoadAsync(session, cancellationToken);
        var revision = LastChangeOf(section, stored)?.Version ?? 0;
        if (revision != expectedRevision) return new(SettingOutcome.Conflict, revision, []);

        var before = composer.Read(section, stored);
        var after = ValuesAfter(before, values);
        var failures = FailuresOf(before, after, values);
        if (failures.Count > 0) return new(SettingOutcome.Refused, revision, failures);

        var changes = ChangesOf(before, after);
        if (changes.Count == 0) return new(SettingOutcome.Unchanged, revision, []);

        await storage.SaveAsync(session, changes, cancellationToken);

        // As the projection counts, under the lock that keeps every other change out
        return new(SettingOutcome.Saved, stored.Revision + changes.Count, []);
    }

    private Dictionary<string, string> ValuesAfter(StoredSection before, IReadOnlyDictionary<string, string?> values)
    {
        var after = new Dictionary<string, string>(before.Values);

        foreach (var setting in before.Section.Settings.Where(setting => values.ContainsKey(setting.Name)))
        {
            var path = before.Section.PathOf(setting);

            var text = Entered(values, setting);

            // Nobody means an empty secret by a space in its field
            if (setting.IsSecret && text is "") continue;

            if (text is not null) text = composer.Normalize(before.Section, setting, text);

            // What is configured anyway stays out of the database, so that a later change there counts
            if (text is null || (!setting.IsSecret && text == composer.DefaultOf(before.Section, setting)))
                after.Remove(path);
            else
                after[path] = text;
        }

        return after;
    }

    // Postgres stores no null character in jsonb
    private static string? Entered(IReadOnlyDictionary<string, string?> values, EditableSetting setting) =>
        values.GetValueOrDefault(setting.Name)?.Replace("\0", "").Trim();

    private IReadOnlyList<SettingFailure> FailuresOf(
        StoredSection before, Dictionary<string, string> after, IReadOnlyDictionary<string, string?> values)
    {
        var section = before.Section;
        var lost = section.Settings
            .Where(setting => before.Unreadable.Contains(section.PathOf(setting)) && !values.ContainsKey(setting.Name))
            .Select(setting => new SettingFailure(setting.Name, LostSecret))
            .ToList();

        if (lost.Count > 0) return lost;

        return
        [
            .. composer
                .Check(section, after)
                .Select(failure => new SettingFailure(failure.PropertyName, InWords(section, failure.ErrorMessage))),
            .. section.Settings
                .Where(setting => setting.SentTo is not null && string.IsNullOrEmpty(Entered(values, setting)))
                .Where(setting => GoesElsewhere(setting, before, after))
                .Select(setting => new SettingFailure(setting.Name, MovedSecret))
        ];
    }

    // Nobody can read a secret here, so whoever names another address for it has to know it
    private bool GoesElsewhere(EditableSetting secret, StoredSection before, Dictionary<string, string> after)
    {
        var section = before.Section;
        var path = section.PathOf(secret);
        var address = section.Settings.Single(setting => setting.Name == secret.SentTo);
        var target = ValueOf(address, after);
        if (target.Length == 0 || ValueOf(secret, after).Length == 0) return false;

        // The configured secret belongs to the configured address
        var isStored = after.TryGetValue(path, out var text);
        if (!isStored && target == composer.DefaultOf(section, address)) return false;

        var isSame = text == before.Values.GetValueOrDefault(path) && !before.Unreadable.Contains(path);
        return !isSame || target != ValueOf(address, before.Values);

        string ValueOf(EditableSetting setting, IReadOnlyDictionary<string, string> stored) =>
            stored.GetValueOrDefault(section.PathOf(setting)) ?? composer.DefaultOf(section, setting);
    }

    // The log names a setting by its key, the dashboard by its label
    private static string InWords(EditableSection section, string message) =>
        section.Settings.Aggregate(
            message, (text, setting) => text.Replace($"{section.Key}:{setting.Name}", setting.Label));

    private List<object> ChangesOf(StoredSection before, Dictionary<string, string> after)
    {
        var section = before.Section;
        var changes = new List<object>();

        foreach (var setting in section.Settings)
        {
            var path = section.PathOf(setting);
            var configured = setting.IsSecret ? null : composer.DefaultOf(section, setting);
            var old = before.Values.GetValueOrDefault(path);
            var oldShown = setting.IsSecret ? null : old ?? configured;
            var wasStored = old is not null || before.Unreadable.Contains(path);

            if (after.TryGetValue(path, out var text))
            {
                var stored = setting.IsSecret ? secrets.Protect(text) : text;
                if (text != old) changes.Add(new SettingChanged(path, oldShown, stored, setting.IsSecret));
            }
            else if (wasStored)
            {
                changes.Add(new SettingReset(path, oldShown, configured, setting.IsSecret));
            }
        }

        return changes;
    }

    private async Task ReloadAsync()
    {
        try
        {
            // Not the caller's token: the change is saved, and the caller who left doesn't take it back
            await settings.ReloadAsync(CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "The settings can't be read right now, the watcher tries again");
        }
    }

    private static StoredSetting? LastChangeOf(EditableSection section, SettingOverrides stored) =>
        section.Settings
            .Select(setting => stored.Settings.GetValueOrDefault(section.PathOf(setting)))
            .OfType<StoredSetting>()
            .MaxBy(setting => setting.Version);
}
