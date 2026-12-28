using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Settings.Results;
using Crawlstone.Engine.Settings.Storage;

namespace Crawlstone.Engine.Settings.Changes;

/// <summary>
/// Brings the stored settings into the configuration, whose options then reload.
/// </summary>
public sealed class StoredSettings(
    SettingsStorage storage, SettingsComposer composer, StoredConfigurationProvider configuration,
    IEnumerable<EditableSection> sections, ILiveFeed feed, ILogger<StoredSettings> logger)
{
    private readonly SemaphoreSlim _reloading = new(1, 1);

    // What was logged already, since a reload finds the same problems again
    private readonly HashSet<string> _reported = [];

    private volatile LoadedSettings? _loaded;

    public bool IsLoaded => _loaded is not null;

    /// <summary>
    /// Reads the settings and publishes them when they changed.
    /// </summary>
    public async Task ReloadAsync(CancellationToken cancellationToken)
    {
        // One reload at a time, each reading on its turn, so an older state never replaces a newer one
        await _reloading.WaitAsync(cancellationToken);
        try
        {
            var stored = await storage.LoadAsync(cancellationToken);
            var loaded = new LoadedSettings(stored.Revision, [.. sections.Select(item => composer.Read(item, stored))]);
            if (_loaded?.IsSameAs(loaded) is true) return;

            Report(stored, loaded);
            _loaded = loaded;
            configuration.Publish(loaded.Published);
            logger.LogInformation("Applied revision {Revision} of the settings", stored.Revision);

            feed.Publish(new LiveUpdate(LiveTopics.Settings));
        }
        finally
        {
            _reloading.Release();
        }
    }

    private void Report(SettingOverrides stored, LoadedSettings loaded)
    {
        foreach (var section in loaded.Sections)
        {
            foreach (var path in section.Unreadable.Where(path => _reported.Add($"{path} {stored.VersionOf(path)}")))
            {
                logger.LogError("The secret setting {Setting} cannot be decrypted and must be entered again", path);
            }

            var name = section.Section.Key;
            var refusals = string.Join(" ", section.Refusals);
            if (section.Problem is SettingProblem.NoLongerAccepted && _reported.Add($"{name} {refusals}"))
                logger.LogError(
                    "The stored settings of {Section} are not accepted, so the configured ones apply: {Problems}",
                    name, refusals);
        }

        foreach (var path in ForeignPathsOf(stored).Where(_reported.Add))
        {
            logger.LogWarning(
                "The stored setting {Setting} has no effect, only the configuration sets it", path);
        }
    }

    private IEnumerable<string> ForeignPathsOf(SettingOverrides stored)
    {
        var known = sections
            .SelectMany(section => section.Settings.Select(section.PathOf))
            .ToHashSet();

        return stored.Settings.Keys.Where(path => stored.OverrideOf(path) is not null && !known.Contains(path));
    }
}
