using Crawlstone.Engine.Infrastructure.Live;
using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Settings;

/// <summary>The stored overrides this instance has in force. Until the first load there are none.</summary>
public sealed class StoredSettings(
    SettingsStorage storage, SettingSecrets secrets, SettingsOverlay overlay, ILiveFeed feed,
    ILogger<StoredSettings> logger)
{
    private readonly SemaphoreSlim _reloading = new(1, 1);

    // What was logged already, since a reload finds the same problems again
    private readonly HashSet<(string Path, int Version)> _reported = [];

    private volatile LoadedSettings? _loaded;

    public bool IsLoaded => _loaded is not null;

    public LoadedSettings Current => _loaded ?? LoadedSettings.None;

    /// <summary>
    /// Reads the overrides and puts them in force when they changed. One reload at a time, each reading only when it
    /// has its turn, so an older state never replaces a newer one.
    /// </summary>
    public async Task ReloadAsync(CancellationToken cancellationToken)
    {
        await _reloading.WaitAsync(cancellationToken);
        try
        {
            var stored = await storage.LoadAsync(cancellationToken);
            var readable = ReadableOverrides.Of(stored, secrets);
            if (IsInForce(stored, readable)) return;

            Apply(stored, readable);
        }
        finally
        {
            _reloading.Release();
        }
    }

    // The same revision differs once the key of a secret reaches this instance late
    private bool IsInForce(SettingOverrides stored, ReadableOverrides readable) =>
        _loaded is { } loaded
        && loaded.Stored.Revision == stored.Revision
        && loaded.Readable.Unreadable.SetEquals(readable.Unreadable);

    private void Apply(SettingOverrides stored, ReadableOverrides readable)
    {
        var refused = overlay.Apply(readable.Items);
        _loaded = new LoadedSettings(stored, readable);

        ReportUnreadable(stored, readable);
        ReportRefused(stored, refused);
        logger.LogInformation("Applied revision {Revision} of the settings", stored.Revision);

        feed.Publish(new LiveUpdate(LiveTopics.Settings));
    }

    private void ReportUnreadable(SettingOverrides stored, ReadableOverrides readable)
    {
        foreach (var path in readable.Unreadable)
        {
            if (!_reported.Add((path, stored.VersionOf(path)))) continue;

            logger.LogError("The secret setting {Setting} cannot be decrypted and must be entered again", path);
        }
    }

    private void ReportRefused(SettingOverrides stored, IReadOnlyDictionary<string, IReadOnlyList<string>> refused)
    {
        foreach (var (path, problems) in refused)
        {
            if (!_reported.Add((path, stored.VersionOf(path)))) continue;

            logger.LogError(
                "The stored setting {Setting} is no longer accepted, so its default applies: {Problems}",
                path, string.Join(" ", problems));
        }
    }
}
