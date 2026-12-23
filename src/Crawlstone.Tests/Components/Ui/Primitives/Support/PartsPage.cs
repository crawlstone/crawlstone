using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Crawlstone.Tests.Components.Ui.Primitives.Support;

// A page around an owner and its parts, which writes them anew on every render as a page's markup does
public sealed class PartsPage : ComponentBase
{
    [Parameter, EditorRequired]
    public PartsOwner Owner { get; set; }

    [Parameter, EditorRequired]
    public string Label { get; set; } = "";

    // The parts as the page writes them; a wrapper among them can tell the page through Loaded
    [Parameter, EditorRequired]
    public RenderFragment<PartsPage> Parts { get; set; } = _ => _ => { };

    public int Renders { get; private set; }

    // A callback to the page with nothing to do but render it again, as any handler on a page does
    public EventCallback Loaded => EventCallback.Factory.Create(this, () => { });

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        Renders++;
        builder.AddContent(0, PartsMarkup.Owner(Owner, Label, Parts(this)));
    }
}
