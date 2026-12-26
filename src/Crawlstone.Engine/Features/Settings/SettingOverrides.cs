using System.Collections.Immutable;

namespace Crawlstone.Engine.Features.Settings;

// The count is not named Version, since Marten writes the stream version there and lacks it while projecting
/// <summary>
/// Every setting the dashboard ever changed.
/// </summary>
/// <param name="Id">The stream the settings events go to, always <see cref="StreamId"/>.</param>
/// <param name="Revision">Counts the changes of all settings together.</param>
/// <param name="Settings">The last change of each setting, by path.</param>
public sealed record SettingOverrides(Guid Id, int Revision, ImmutableDictionary<string, StoredSetting> Settings)
{
    /// <summary>
    /// The fixed id of the one settings stream of the whole app.
    /// </summary>
    public static Guid StreamId { get; } = new("0193a5c0-5e77-7000-8000-000000000001");

    /// <summary>
    /// The state before any setting was changed.
    /// </summary>
    public static SettingOverrides None { get; } = new(StreamId, 0, []);

    /// <summary>
    /// The version of the setting's last change, <c>0</c> when nobody changed it.
    /// </summary>
    public int VersionOf(string path) => Settings.GetValueOrDefault(path)?.Version ?? 0;

    /// <summary>
    /// The stored setting at that path, <c>null</c> when the configured value applies.
    /// </summary>
    public StoredSetting? OverrideOf(string path) =>
        Settings.GetValueOrDefault(path) is { Value: not null } setting
            ? setting
            : null;

    public SettingOverrides With(string path, StoredSetting setting) =>
        this with
        {
            Revision = setting.Version,
            Settings = Settings.SetItem(path, setting)
        };
}
