using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Settings;

/// <summary>
/// The stored values of a section by path, secrets in clear, and the paths of those that can't be decrypted. A class,
/// since a record would print the secrets.
/// </summary>
public sealed class StoredSection(
    EditableSection section, IReadOnlyDictionary<string, string> values, IReadOnlyList<string> unreadable)
{
    public EditableSection Section { get; } = section;

    public IReadOnlyDictionary<string, string> Values { get; } = values;

    public IReadOnlyList<string> Unreadable { get; } = unreadable;

    // What the validator says of the values, which nobody asks while one is missing
    public IReadOnlyList<string> Refusals { get; init; } = [];

    // The section counts as a whole: half of a sign-in provider would be mixed with half of another
    public SettingProblem? Problem =>
        this switch
        {
            { Unreadable.Count: > 0 } => SettingProblem.MustBeEnteredAgain,
            { Refusals.Count: > 0 } => SettingProblem.NoLongerAccepted,
            _ => null
        };

    public bool IsInForce => Problem is null && Section.IgnoredBy is null;
}
