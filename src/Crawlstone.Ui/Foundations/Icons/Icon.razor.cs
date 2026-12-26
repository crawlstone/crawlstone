using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Foundations.Icons;

/// <summary>
/// A Lucide icon as inline SVG, hidden from assistive technology unless it has a label.
/// </summary>
public partial class Icon
{
    [Parameter, EditorRequired]
    public IconName Name { get; set; }

    /// <summary>
    /// The icon's accessible name, for an icon that carries meaning no text beside it gives.
    /// </summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>
    /// A fixed edge; without one the icon takes <c>--icon-size</c> from its container, 16 px by default.
    /// </summary>
    [Parameter]
    public IconSize? Size { get; set; }

    /// <summary>
    /// A state color; without one the icon draws in the text color around it.
    /// </summary>
    [Parameter]
    public Tone? Tone { get; set; }

    private bool IsLabelled => !string.IsNullOrWhiteSpace(Label);
}
