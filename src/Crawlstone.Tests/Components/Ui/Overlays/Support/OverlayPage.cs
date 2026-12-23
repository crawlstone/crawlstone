using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Crawlstone.Tests.Components.Ui.Overlays.Support;

// A page around a menu or a palette: it builds the entries anew per render, binds Open, renders after each callback
public sealed class OverlayPage : ComponentBase
{
    private readonly List<bool> _openChanges = [];

    [Parameter, EditorRequired]
    public RenderFragment<OverlayPage> Content { get; set; } = _ => _ => { };

    public bool Open { get; private set; } = true;

    public IReadOnlyList<bool> OpenChanges => _openChanges;

    // Bound as @bind-Open binds it
    public EventCallback<bool> OpenChanged => EventCallback.Factory.Create<bool>(this, ChangeOpen);

    // As a page creates an entry's OnSelect, so the page renders again once the action ran
    public EventCallback Selecting(Action action) => EventCallback.Factory.Create(this, action);

    // A render of the page that changes nothing of the overlay, as anything else on the page sets off
    public void Refresh() => StateHasChanged();

    protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, Content(this));

    private void ChangeOpen(bool open)
    {
        Open = open;
        _openChanges.Add(open);
    }
}
