namespace Crawlstone.Engine.Features.Settings;

/// <summary>
/// The last thing that happened to a setting. A reset one stays with no `Value`, so its version never comes back.
/// </summary>
public sealed record StoredSetting(
    string? Value,
    bool IsSecret,
    int Version,
    DateTimeOffset ChangedAt,
    string? ChangedBy
);
