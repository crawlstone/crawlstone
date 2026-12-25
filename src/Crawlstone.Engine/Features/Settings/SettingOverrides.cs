using System.Collections.Immutable;

namespace Crawlstone.Engine.Features.Settings;

/// <summary>
/// Every setting the dashboard ever touched, by path. `Revision` counts the changes of all of them; it isn't called
/// `Version`, since Marten writes the stream's into a member of that name, which it doesn't know yet when it projects.
/// </summary>
public sealed record SettingOverrides(Guid Id, int Revision, ImmutableDictionary<string, StoredSetting> Settings)
{
    // One stream for the whole app, under a fixed id
    public static Guid StreamId { get; } = new("0193a5c0-5e77-7000-8000-000000000001");

    public static SettingOverrides None { get; } = new(StreamId, 0, []);

    // Zero for a setting nobody changed yet
    public int VersionOf(string path) => Settings.GetValueOrDefault(path)?.Version ?? 0;

    // Null when the configured value applies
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
