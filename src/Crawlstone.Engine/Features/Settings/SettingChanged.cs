namespace Crawlstone.Engine.Features.Settings;

/// <summary>
/// The dashboard set a setting.
/// </summary>
/// <param name="Path">The path of the setting.</param>
/// <param name="OldValue">
/// The stored or else configured value before, <c>null</c> for a secret.
/// </param>
/// <param name="NewValue">The value set, as ciphertext for a secret.</param>
/// <param name="IsSecret">Whether the setting holds a secret.</param>
public sealed record SettingChanged(
    string Path,
    string? OldValue,
    string NewValue,
    bool IsSecret
);
