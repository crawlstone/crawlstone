using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Forms.RadioGroups;

/// <summary>
/// One choice of a <see cref="RadioGroup{TValue}"/>: a radio and its label.
/// Further attributes land on the radio <c>input</c>, the class on its wrapper.
/// </summary>
public partial class RadioGroupItem<TValue>
{
    private readonly string _id = ElementIds.Next("radio");

    /// <summary>
    /// The value the group takes when this item is chosen.
    /// </summary>
    [Parameter, EditorRequired]
    public TValue Value { get; set; } = default!;

    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// The item's label.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [CascadingParameter]
    private RadioGroup<TValue>? Owner { get; set; }

    private RadioGroup<TValue> Group =>
        Owner ?? throw new InvalidOperationException($"A {nameof(RadioGroupItem<>)} belongs inside a RadioGroup.");

    private Task SelectAsync() => Group.SelectAsync(Value);
}
