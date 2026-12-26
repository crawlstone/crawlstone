namespace Crawlstone.Engine.Features.Settings;

/// <summary>
/// Why a section's stored values are not in force, so that the configured ones apply.
/// </summary>
public enum SettingProblem
{
    /// <summary>
    /// The key that encrypted a secret is lost.
    /// </summary>
    MustBeEnteredAgain,

    /// <summary>
    /// The validator refuses them beside what is configured now.
    /// </summary>
    NoLongerAccepted
}
