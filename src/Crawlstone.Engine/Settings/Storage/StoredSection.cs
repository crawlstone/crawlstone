using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Settings.Results;

namespace Crawlstone.Engine.Settings.Storage;

// A class, since a record would print the secrets
/// <summary>
/// The stored values of a settings section, secrets decrypted.
/// </summary>
public sealed class StoredSection(
    EditableSection section, IReadOnlyDictionary<string, string> values, IReadOnlyList<string> unreadable)
{
    /// <summary>
    /// The section the values belong to.
    /// </summary>
    public EditableSection Section { get; } = section;

    /// <summary>
    /// The stored values by path, secrets in clear.
    /// </summary>
    public IReadOnlyDictionary<string, string> Values { get; } = values;

    /// <summary>
    /// The paths of the secrets that can't be decrypted.
    /// </summary>
    public IReadOnlyList<string> Unreadable { get; } = unreadable;

    /// <summary>
    /// What the validator says of the values, empty while a secret is unreadable.
    /// </summary>
    public IReadOnlyList<string> Refusals { get; init; } = [];

    /// <summary>
    /// Why the values are not in force, <c>null</c> when nothing is wrong with them.
    /// </summary>
    public SettingProblem? Problem =>
        // The section counts as a whole: half of a sign-in provider would be mixed with half of another
        this switch
        {
            { Unreadable.Count: > 0 } => SettingProblem.MustBeEnteredAgain,
            { Refusals.Count: > 0 } => SettingProblem.NoLongerAccepted,
            _ => null
        };

    /// <summary>
    /// Whether the stored values apply to the configuration.
    /// </summary>
    public bool IsInForce => Problem is null && Section.IgnoredBy is null;
}
