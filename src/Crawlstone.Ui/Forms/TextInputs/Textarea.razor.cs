using System.Globalization;
using Crawlstone.Ui.Primitives.Focus;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Forms.TextInputs;

/// <summary>
/// A text field for several lines that grows with its content, like an Input in every other respect.
/// </summary>
public partial class Textarea
{
    private ElementReference _control;

    /// <summary>
    /// An example of the expected text, never a replacement for a label.
    /// </summary>
    [Parameter]
    public string? Placeholder { get; set; }

    [Parameter]
    public bool ReadOnly { get; set; }

    /// <summary>
    /// The lines the field shows at least, before it grows with its content.
    /// </summary>
    [Parameter]
    public int? Rows { get; set; }

    // Growing with the content ignores rows, so the stylesheet turns them into the minimum height instead
    private string? RowsStyle =>
        Rows is { } rows
            ? $"--textarea-rows: {rows.ToString(CultureInfo.InvariantCulture)}"
            : null;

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
