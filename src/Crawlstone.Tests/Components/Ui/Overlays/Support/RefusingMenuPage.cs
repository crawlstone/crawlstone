using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Crawlstone.Tests.Components.Ui.Overlays.Support;

// A page that binds a menu's Open but keeps it closed until it allows an open, as a page that refuses one does
public sealed class RefusingMenuPage : ComponentBase
{
    [Parameter, EditorRequired]
    public RenderFragment<RefusingMenuPage> Content { get; set; } = _ => _ => { };

    public bool AllowsOpen { get; set; }

    public bool Open { get; private set; }

    // Bound as @bind-Open binds it, except that an open stays refused until the page allows it
    public EventCallback<bool> OpenChanged => EventCallback.Factory.Create<bool>(this, ChangeOpen);

    protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, Content(this));

    private void ChangeOpen(bool open)
    {
        if (open && !AllowsOpen) return;

        Open = open;
    }
}
