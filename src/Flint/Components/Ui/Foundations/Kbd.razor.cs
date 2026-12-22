using Microsoft.AspNetCore.Components;

namespace Flint.Components.Ui.Foundations;

/// <summary>One key of a keyboard shortcut, such as "K" or "Esc".</summary>
public partial class Kbd
{
    [Parameter]
    public RenderFragment? ChildContent { get; set; }
}
