using Crawlstone.Components.Ui.Primitives;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Ui.Forms;

/// <summary>
/// A one-line text field: its value follows every keystroke, and an EditContext validates it once the edit is done.
/// </summary>
public partial class Input
{
    private ElementReference _control;

    [Parameter]
    public InputType Type { get; set; } = InputType.Text;

    /// <summary>An example of the expected value, never a replacement for a label.</summary>
    [Parameter]
    public string? Placeholder { get; set; }

    /// <summary>Shows the value and lets it be selected and copied, but not changed.</summary>
    [Parameter]
    public bool ReadOnly { get; set; }

    /// <summary>
    /// Moves focus to the field, as a form does to its first error on submit; before the field's first render it does
    /// nothing, so a page calls it once the render that shows the field is done.
    /// </summary>
    public ValueTask FocusAsync() => _control.FocusIfRenderedAsync();

    // For a focus that a script moves
    internal ElementReference Element => _control;
}
