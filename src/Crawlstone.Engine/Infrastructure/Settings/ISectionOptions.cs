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
    /// How a setting is entered, from the type of its property.
    /// </summary>
    SettingKind KindOf(EditableSetting setting);

    /// <summary>
    /// The one way a value is written, so <c>True</c> and <c>true</c> are no change.
    /// It is <c>null</c> when the property can't hold the value.
    /// </summary>
    string? Normalize(EditableSetting setting, string text);

    /// <summary>
    /// The class's own value of a setting nobody configured.
    /// </summary>
    string DefaultOf(EditableSetting setting);

    /// <summary>
    /// What the options' validator says of these values, by configuration key.
    /// </summary>
    IReadOnlyList<ValidationFailure> Check(IReadOnlyDictionary<string, string?> values);
}
