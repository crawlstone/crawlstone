using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Forms.RadioGroups;

/// <summary>
/// A choice of one value from a few, as native radios that share a name, so the arrow keys move the choice.
/// </summary>
public partial class RadioGroup<TValue>
{
    private readonly string _labelId = ElementIds.Next("radio-group-label");

    /// <summary>
    /// The group's visible name; inside a FormField the field's label names it instead.
    /// </summary>
    [Parameter]
    public string? Label { get; set; }

    [Parameter]
    public RadioGroupOrientation Orientation { get; set; } = RadioGroupOrientation.Vertical;

    /// <summary>
    /// The group's <see cref="RadioGroupItem{TValue}"/> items.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    // The name every radio of the group carries, which makes the browser treat them as one choice
    internal string Name { get; } = ElementIds.Next("radio-group");

    internal bool ItemsDisabled => IsDisabled;

    private string? LabelId =>
        (Label, Field) switch
        {
            ({ }, _) => _labelId,
            (null, { } context) => context.LabelId,
            _ => null
        };

    internal bool IsChecked(TValue value) => EqualityComparer<TValue>.Default.Equals(value, Value);

    // The item's radio raised the change, so the group renders itself to move the check in every item
    internal async Task SelectAsync(TValue value)
    {
        await ChangeValueAsync(value);
        NotifyValueCommitted();
        StateHasChanged();
    }
}
