using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Settings.Results;

/// <summary>
/// A setting as the dashboard shows it.
/// </summary>
/// <param name="Setting">The declaration of the setting.</param>
/// <param name="Value">The stored value, or else the configured one, <c>null</c> for a secret.</param>
/// <param name="IsSet">Whether there is a value that can be read; for a secret nothing else is shown.</param>
public sealed record SettingState(EditableSetting Setting, string? Value, bool IsSet)
{
    /// <summary>
    /// How the setting is entered.
    /// </summary>
    public SettingKind Kind { get; init; }
}
