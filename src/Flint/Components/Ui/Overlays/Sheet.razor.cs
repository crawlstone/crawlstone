using Microsoft.AspNetCore.Components;

namespace Flint.Components.Ui.Overlays;

/// <summary>A modal panel along the right or left edge, for the details of a row without leaving the list.</summary>
public partial class Sheet() : ModalBase("sheet")
{
    [Parameter]
    public SheetSide Side { get; set; } = SheetSide.Right;

    [Parameter]
    public SheetSize Size { get; set; } = SheetSize.Default;
}
