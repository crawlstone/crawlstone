namespace Crawlstone.Engine.Features.Settings;

/// <summary>
/// A setting went back to its configured value.
/// </summary>
/// <param name="Path">The path of the setting.</param>
/// <param name="OldValue">The stored value before the reset, <c>null</c> for a secret.</param>
/// <param name="NewValue">The configured value that applies now, <c>null</c> for a secret.</param>
/// <param name="IsSecret">Whether the setting holds a secret.</param>
public sealed record SettingReset(
    string Path,
    string? OldValue,
    string? NewValue,
    bool IsSecret
);
