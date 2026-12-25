namespace Crawlstone.Engine.Features.Settings;

// Why a section's stored values are not in force and the configured ones are
public enum SettingProblem
{
    // The key that encrypted a secret is lost
    MustBeEnteredAgain,

    // The validator refuses them, beside what is configured now
    NoLongerAccepted
}
