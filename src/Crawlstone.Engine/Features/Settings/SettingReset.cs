namespace Crawlstone.Engine.Features.Settings;

/// <summary>A setting went back to its configured value, which `NewValue` holds unless it is a secret.</summary>
public sealed record SettingReset(
    string Path,
    string? OldValue,
    string? NewValue,
    bool IsSecret
);
