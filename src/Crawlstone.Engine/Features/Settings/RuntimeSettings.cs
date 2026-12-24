using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Settings;

/// <summary>
/// The one way to read and change runtime settings by path. Code that only uses a setting takes
/// `IOptionsMonitor&lt;T&gt;`. No Wolverine command, since a queue or dead letter would store a secret in clear.
/// </summary>
public sealed class RuntimeSettings(
    SettingsCatalog catalog, StoredSettings settings, SettingsStorage storage, SettingDecisions decisions,
    ILogger<RuntimeSettings> logger)
{
    /// <summary>A section's settings in the order of the page.</summary>
    public IReadOnlyList<SettingState> List(SettingsSection section) => [.. section.Settings.Select(StateOf)];

    /// <summary>The setting as it is on this instance; throws a `CrawlstoneException` when there is none.</summary>
    public SettingState Get(string path) => StateOf(Find(path));

    /// <summary>
    /// Stores the value, in `SettingText`'s form, unless the setting changed since `expectedVersion` or refuses it.
    /// It is in force on this instance when the task completes and on the others moments later.
    /// </summary>
    public async Task<SettingResult> ChangeAsync(
        string path, string value, int expectedVersion, Caller by, CancellationToken cancellationToken)
    {
        var setting = Find(path);
        var text = value.Trim();
        if (setting.IsSecret && text.Length == 0)
            return Refused(setting, [$"{setting.Label} needs a value."]);

        return await SaveAsync(setting, expectedVersion, by, Decide, cancellationToken);

        SettingDecision Decide(SettingOverrides stored) => decisions.Change(setting, text, stored);
    }

    /// <summary>Removes the override, so the bootstrap value applies again.</summary>
    public async Task<SettingResult> ResetAsync(
        string path, int expectedVersion, Caller by, CancellationToken cancellationToken)
    {
        var setting = Find(path);
        return await SaveAsync(setting, expectedVersion, by, Decide, cancellationToken);

        SettingDecision Decide(SettingOverrides stored) => decisions.Reset(setting, stored);
    }

    private async Task<SettingResult> SaveAsync(
        SettingDefinition setting, int expectedVersion, Caller by, Func<SettingOverrides, SettingDecision> decide,
        CancellationToken cancellationToken)
    {
        var (outcome, version, problems) =
            await StoreAsync(setting, expectedVersion, by, decide, cancellationToken);

        return outcome is SettingOutcome.Refused
            ? Refused(setting, problems)
            : await ResultAsync(outcome, setting, version);
    }

    // Checked and saved under the session's lock, which no listener may run under, so no reload belongs in here
    private async Task<(SettingOutcome Outcome, int? Version, IReadOnlyList<string> Problems)> StoreAsync(
        SettingDefinition setting, int expectedVersion, Caller by, Func<SettingOverrides, SettingDecision> decide,
        CancellationToken cancellationToken)
    {
        await using var session = await storage.OpenChangeAsync(by.Name, cancellationToken);
        var stored = await storage.LoadAsync(session, cancellationToken);
        if (stored.VersionOf(setting.Path) != expectedVersion) return (SettingOutcome.Conflict, null, []);

        var decision = decide(stored);
        if (decision.Problems.Count > 0) return (SettingOutcome.Refused, null, decision.Problems);
        if (decision.Change is null) return (SettingOutcome.Unchanged, null, []);

        await storage.SaveAsync(session, decision.Change, cancellationToken);

        // As the projection counts, under the lock that keeps every other change out
        return (SettingOutcome.Saved, stored.Revision + 1, []);
    }

    private SettingResult Refused(SettingDefinition setting, IReadOnlyList<string> problems) =>
        new(SettingOutcome.Refused, StateOf(setting), problems);

    // With the state as it is now, so the caller sees its own change or the one that came before it
    private async Task<SettingResult> ResultAsync(SettingOutcome outcome, SettingDefinition setting, int? version)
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

        return new(outcome, StateOf(setting), [])
        {
            SavedVersion = version
        };
    }

    private SettingState StateOf(SettingDefinition setting)
    {
        var loaded = settings.Current;
        var stored = loaded.Stored.Settings.GetValueOrDefault(setting.Path);
        var composition = SectionOf(setting).Compose(loaded.Readable.Items);
        var value = setting.Read(composition.Options);
        var bootstrap = decisions.DefaultOf(setting);

        return new(setting, stored?.Version ?? 0)
        {
            Value = setting.IsSecret ? null : value,
            Default = setting.IsSecret ? null : bootstrap,
            HasDefault = bootstrap.Length > 0,
            IsSet = value.Length > 0,
            IsOverridden = stored?.Value is not null,
            Problem = ProblemOf(setting.Path, loaded, composition),
            ChangedAt = stored?.ChangedAt,
            ChangedBy = stored?.ChangedBy
        };
    }

    private static SettingProblem? ProblemOf(string path, LoadedSettings loaded, SectionComposition composition)
    {
        if (loaded.Readable.Unreadable.Contains(path)) return SettingProblem.MustBeEnteredAgain;

        return composition.Refused.ContainsKey(path)
            ? SettingProblem.NoLongerAccepted
            : null;
    }

    private IRuntimeSection SectionOf(SettingDefinition setting) => catalog.FindSection(setting.Path)!;

    private SettingDefinition Find(string path) => catalog.Find(path) ?? throw NotFound(path);

    private static CrawlstoneException NotFound(string path) =>
        new(new CrawlstoneError(ErrorCode.NotFound, $"There is no setting {path}."));
}
