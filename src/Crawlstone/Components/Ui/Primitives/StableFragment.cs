using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Crawlstone.Components.Ui.Primitives;

/// <summary>
/// Renders a fragment, and again only when its parent passes another one, so a parent that renders often for itself,
/// a split pane during a drag, leaves the content alone. A page's own render passes a new fragment, which renders.
/// </summary>
internal sealed class StableFragment : ComponentBase
{
    private RenderFragment? _rendered;

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    // Razor markup finds public components only, so it places this one through a fragment
    public static RenderFragment Of(RenderFragment? content) =>
        builder =>
        {
            builder.OpenComponent<StableFragment>(0);
            builder.AddComponentParameter(1, nameof(ChildContent), content);
            builder.CloseComponent();
        };

    protected override bool ShouldRender() => !ReferenceEquals(ChildContent, _rendered);

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        _rendered = ChildContent;
        builder.AddContent(0, ChildContent);
    }
}
