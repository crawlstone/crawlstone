namespace Crawlstone.Components.Ui.Primitives;

/// <summary>
/// What a FormField cascades to the control inside it, so its label, description and error point at that control.
/// </summary>
/// <param name="ControlId">
/// The id the control puts on its focusable element, which the label's <c>for</c> names.
/// </param>
/// <param name="LabelId">The label's id, for a control a label's <c>for</c> cannot name (a radio group).</param>
/// <param name="DescribedBy">
/// The ids of the description and the error, space separated, or null when there is none.
/// </param>
public sealed record FieldContext(
    string ControlId,
    string LabelId,
    string? DescribedBy,
    bool Invalid,
    bool Disabled,
    bool Required
);
