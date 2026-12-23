using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Ui.Foundations;

/// <summary>
/// A key combination: the Kbd keys inside it are pressed together, as nested kbd elements mean in HTML.
/// </summary>
public partial class KbdGroup
{
    [Parameter]
    public RenderFragment? ChildContent { get; set; }
}
