namespace Crawlstone.Engine.Features.Settings;

/// <summary>
/// Settings of <see cref="SettingsWatcher"/>.
/// </summary>
public sealed class SettingsWatcherOptions
{
    /// <summary>
    /// How long the listening connection may stay silent before it is checked, in real time.
    /// </summary>
    public TimeSpan Heartbeat { get; set; } = TimeSpan.FromSeconds(30);
}
