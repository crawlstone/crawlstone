using FluentValidation.Results;

namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>
/// The options class behind an editable section.
/// </summary>
public interface ISectionOptions
{
    /// <summary>
    /// The section the options class stands behind.
    /// </summary>
    EditableSection Section { get; }

    /// <summary>
    /// The class's own value of a setting nobody configured.
    /// </summary>
    string DefaultOf(EditableSetting setting);

    /// <summary>
    /// What the options' validator says of these values, by configuration key.
    /// </summary>
    IReadOnlyList<ValidationFailure> Check(IReadOnlyDictionary<string, string?> values);
}
