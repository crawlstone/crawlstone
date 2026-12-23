using Microsoft.AspNetCore.Components;

namespace Crawlstone.Tests.Components.Ui.DataDisplay.Support;

// Stands for a cell with state of its own, such as an open menu: it notes the item it was first given
public sealed class CellProbe : ComponentBase
{
    private string? _first;

    [Parameter]
    public string Host { get; set; } = "";

    public bool KeptItsItem => _first == Host;

    protected override void OnInitialized() => _first = Host;
}
