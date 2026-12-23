using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Gallery;

public partial class GallerySection
{
    [Parameter, EditorRequired]
    public string Title { get; set; } = "";

    [Parameter]
    public RenderFragment? ChildContent { get; set; }
}
