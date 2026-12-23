using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Crawlstone.Tests.Components.Ui.DataDisplay.Support;

// A row's button that counts how often it was made: a row that keeps its component keeps its element and its focus
public sealed class RowProbe : ComponentBase
{
    [Parameter]
    public string Text { get; set; } = "";

    [Parameter]
    public Action? Made { get; set; }

    protected override void OnInitialized() => Made?.Invoke();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "button");
        builder.AddContent(1, Text);
        builder.CloseElement();
    }
}
