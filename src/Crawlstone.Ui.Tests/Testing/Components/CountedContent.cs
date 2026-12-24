using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Crawlstone.Ui.Tests.Testing.Components;

// Panel content that counts its creations, so a test sees whether a render kept it or made it anew
public sealed class CountedContent : ComponentBase
{
    [Parameter]
    public string Text { get; set; } = "";

    [Parameter]
    public Action? Created { get; set; }

    protected override void OnInitialized() => Created?.Invoke();

    protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, Text);
}
