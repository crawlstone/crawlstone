using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Foundations.Keycaps;

/// <summary>
/// One key of a keyboard shortcut, such as "K" or "Esc".
/// </summary>
public partial class Kbd
{
    [Parameter]
    public RenderFragment? ChildContent { get; set; }
}
