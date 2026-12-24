namespace Crawlstone.Engine.Features.Settings;

// Why a stored value is not in force and the bootstrap value is
public enum SettingProblem
{
    // The key that encrypted the secret is lost
    MustBeEnteredAgain,

    // This release accepts other values than the one that stored it
    NoLongerAccepted
}
