namespace Crawlstone.Engine.Features.Settings;

/// <summary>
/// The dashboard set a setting. A secret's new value is its ciphertext, and its old one is left out.
/// </summary>
public sealed record SettingChanged(
    string Path,
    string? OldValue,
    string NewValue,
    bool IsSecret
);
