using Crawlstone.Components.Ui.Primitives;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Ui.DataDisplay;

/// <summary>
/// What a table row is named by, as a button that opens it: it reads as text, takes the row's place for the arrow
/// keys (<c>data-row-action</c>) and opens once, however often it is pressed before the browser showed that.
/// </summary>
public partial class RowButton
{
    private readonly ActionGate _gate;

    public RowButton() => _gate = new ActionGate(StateHasChanged);

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnClick { get; set; }

    protected override void OnAfterRender(bool firstRender) => _gate.RenderShown();

    private Task OpenAsync() => _gate.RunAsync(() => OnClick.InvokeAsync());

    public void Dispose() => _gate.Dispose();
}
