namespace Crawlstone.Engine.Features.Settings;

public enum SettingOutcome
{
    Saved,

    // It had that value already, so nothing was stored
    Unchanged,

    // Someone else changed the setting since the version the caller saw
    Conflict,

    // The setting, or another one beside it, doesn't accept the value
    Refused
}
