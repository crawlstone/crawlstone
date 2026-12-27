using Crawlstone.Ui.Foundations.Icons;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Foundations.Indicators;

/// <summary>
/// The kind of a thing on a tint of its color, with its name and an icon, never color alone.
/// </summary>
public partial class Tag
{
    [Parameter]
    public Hue Hue { get; set; }

    [Parameter]
    public IconName? Icon { get; set; }

    /// <summary>
    /// The kind's name.
    /// </summary>
    [Parameter, EditorRequired]
    public RenderFragment ChildContent { get; set; } = null!;
}
