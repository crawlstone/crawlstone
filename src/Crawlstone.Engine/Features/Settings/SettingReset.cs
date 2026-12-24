namespace Crawlstone.Engine.Features.Settings;

/// <summary>A runtime setting went back to its bootstrap value, which `NewValue` holds unless it is a secret.</summary>
public sealed record SettingReset(
    string Path,
    string? OldValue,
    string? NewValue,
    bool IsSecret
);
