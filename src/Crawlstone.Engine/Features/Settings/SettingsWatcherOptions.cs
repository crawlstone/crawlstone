namespace Crawlstone.Engine.Features.Settings;

public sealed class SettingsWatcherOptions
{
    // How long the listening connection may stay silent before it is checked, in real time
    public TimeSpan Heartbeat { get; set; } = TimeSpan.FromSeconds(30);
}
