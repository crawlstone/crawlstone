namespace Crawlstone.Engine.Features.Settings;

/// <summary>
/// The last change of a setting.
/// A reset setting stays, so that its version never comes back.
/// </summary>
/// <param name="Value">The stored value, ciphertext for a secret, <c>null</c> after a reset.</param>
/// <param name="IsSecret">Whether the setting holds a secret.</param>
/// <param name="Version">The revision of <see cref="SettingOverrides"/> that the change made.</param>
/// <param name="ChangedAt">When the change was made.</param>
/// <param name="ChangedBy">Who made the change, <c>null</c> when unknown.</param>
public sealed record StoredSetting(
    string? Value,
    bool IsSecret,
    int Version,
    DateTimeOffset ChangedAt,
    string? ChangedBy
);
