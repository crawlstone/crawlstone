using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Settings;

/// <summary>
/// The stored overrides with their secrets in clear, the newest first, and the paths of those that cannot be
/// decrypted. A class, since a record would print the secrets.
/// </summary>
public sealed class ReadableOverrides(IReadOnlyList<SettingOverride> items, IReadOnlySet<string> unreadable)
{
    public IReadOnlyList<SettingOverride> Items { get; } = items;

    public IReadOnlySet<string> Unreadable { get; } = unreadable;

    public static ReadableOverrides Of(SettingOverrides stored, SettingSecrets secrets)
    {
        var items = new List<SettingOverride>();
        var unreadable = new HashSet<string>();
        var overrides = stored.Settings
            .Where(entry => entry.Value.Value is not null)
            .OrderByDescending(entry => entry.Value.Version);

        foreach (var (path, setting) in overrides)
        {
            var text = setting.IsSecret
                ? secrets.Unprotect(setting.Value!)
                : setting.Value;

            if (text is null)
                unreadable.Add(path);
            else
                items.Add(new SettingOverride(path, text));
        }

        return new(items, unreadable);
    }

    public IReadOnlyList<SettingOverride> With(string path, string text) =>
        [new SettingOverride(path, text), .. Without(path)];

    public IReadOnlyList<SettingOverride> Without(string path) => [.. Items.Where(item => item.Path != path)];
}
