using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Overlays.Dialogs;

/// <summary>
/// A modal panel along the right or left edge, for the details of a row without leaving the list.
/// </summary>
public partial class Sheet() : ModalBase("sheet")
{
    [Parameter]
    public SheetSide Side { get; set; } = SheetSide.Right;

    [Parameter]
    public SheetSize Size { get; set; } = SheetSize.Default;

    /// <summary>
    /// Opens with focus on the close button, for a sheet that is read rather than filled in.
    /// Focusing a control far down in the body would scroll the top out of view.
    /// </summary>
    [Parameter]
    public bool FocusClose { get; set; }
}
