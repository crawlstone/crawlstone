using Crawlstone.Ui.Primitives.Focus;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Forms.TextInputs;

/// <summary>
/// A one-line text field whose value follows every keystroke.
/// An EditContext validates it on submit, then with every letter until it is right.
/// </summary>
public partial class Input
{
    private ElementReference _control;

    [Parameter]
    public InputType Type { get; set; } = InputType.Text;

    /// <summary>
    /// An example of the expected value, never a replacement for a label.
    /// </summary>
    [Parameter]
    public string? Placeholder { get; set; }

    /// <summary>
    /// Shows the value and lets it be selected and copied, but not changed.
    /// </summary>
    [Parameter]
    public bool ReadOnly { get; set; }

    /// <summary>
    /// Moves focus to the field, and does nothing before its first render.
    /// Call it once the render that shows the field is done.
    /// </summary>
    public ValueTask FocusAsync() => _control.FocusIfRenderedAsync();

    /// <summary>
    /// The focusable element, for a script that moves the focus.
    /// </summary>
    public ElementReference Element => _control;
}
