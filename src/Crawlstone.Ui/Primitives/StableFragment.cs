using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Crawlstone.Ui.Primitives;

// Renders a fragment again only when the parent passes another one, so a frequent own render leaves it alone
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
