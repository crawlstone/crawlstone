using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Crawlstone.Components.Ui.Primitives;

/// <summary>
/// Renders its content after the components before it in the same render, so a parent can lay out what its child
/// parts declared in this pass, in their document order (QuickGrid collects its columns the same way).
/// </summary>
internal sealed class Deferred : ComponentBase
{
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    // Razor markup finds public components only, so it places this one through a fragment
    public static RenderFragment Of(RenderFragment content) =>
        builder =>
        {
            builder.OpenComponent<Deferred>(0);
            builder.AddComponentParameter(1, nameof(ChildContent), content);
            builder.CloseComponent();
        };

    protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, ChildContent);
}
