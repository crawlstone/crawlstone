namespace Crawlstone.Engine.Features.Settings;

/// <summary>
/// What became of a change to a settings section.
/// </summary>
public enum SettingOutcome
{
    /// <summary>
    /// The change was stored.
    /// </summary>
    Saved,

    /// <summary>
    /// The section had these values already, so nothing was stored.
    /// </summary>
    Unchanged,

    /// <summary>
    /// Someone else changed the section since the revision the caller saw.
    /// </summary>
    Conflict,

    /// <summary>
    /// The section does not accept the values.
    /// </summary>
    Refused
}
