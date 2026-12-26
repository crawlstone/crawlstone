namespace Crawlstone.Ui.Forms.Fields;

/// <summary>
/// What a <c>FormField</c> cascades to its control, so label, description and error point at that control.
/// </summary>
/// <param name="ControlId">The id of the control's focusable element, which the label's <c>for</c> names.</param>
/// <param name="LabelId">The label's id, for a control that <c>for</c> cannot name, such as a radio group.</param>
/// <param name="DescribedBy">The ids of description and error, space separated, <c>null</c> without any.</param>
/// <param name="Invalid">Whether the field has an error.</param>
/// <param name="Disabled">Whether the field is disabled, which disables the control.</param>
/// <param name="Required">Whether the field marks its value as required.</param>
public sealed record FieldContext(
    string ControlId,
    string LabelId,
    string? DescribedBy,
    bool Invalid,
    bool Disabled,
    bool Required
);
