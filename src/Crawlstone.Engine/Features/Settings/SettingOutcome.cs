namespace Crawlstone.Engine.Features.Settings;

public enum SettingOutcome
{
    Saved,

    // It had these values already, so nothing was stored
    Unchanged,

    // Someone else changed the section since the revision the caller saw
    Conflict,

    // The section doesn't accept the values
    Refused
}
