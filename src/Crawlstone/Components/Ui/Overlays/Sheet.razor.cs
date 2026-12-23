using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Ui.Overlays;

/// <summary>A modal panel along the right or left edge, for the details of a row without leaving the list.</summary>
public partial class Sheet() : ModalBase("sheet")
{
    [Parameter]
    public SheetSide Side { get; set; } = SheetSide.Right;

    [Parameter]
    public SheetSize Size { get; set; } = SheetSize.Default;

    /// <summary>
    /// Opens with focus on the close button, for a sheet that is read: the body's first control may stand far down,
    /// and focusing it would scroll the top out of view.
    /// </summary>
    [Parameter]
    public bool FocusClose { get; set; }
}
