using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.DataDisplay.Tables;

/// <summary>
/// The name of a table row, as a button that reads as text and opens the row.
/// It carries <c>data-row-action</c>, so it takes the row's place for the arrow keys.
/// It opens once, however often it is pressed before the browser shows that.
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
