using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Overlays.Dialogs;

/// <summary>
/// A modal dialog centered over the page, for a short task or a confirm.
/// A destructive confirm names the effect in its title and on a <c>ButtonVariant.Destructive</c> button.
/// </summary>
public partial class Dialog() : ModalBase("dialog")
{
    [Parameter]
    public DialogSize Size { get; set; } = DialogSize.Default;

    /// <summary>
    /// Opens with focus on the close button, for a dialog that only informs: an early key press triggers nothing else.
    /// </summary>
    [Parameter]
    public bool FocusClose { get; set; }

    /// <summary>
    /// Whether Escape, a click outside and the close button can close the dialog.
    /// Set it <c>false</c> while the dialog's action runs.
    /// If the browser closes it anyway, keeping <see cref="ModalBase.Open"/> declines the close.
    /// </summary>
    [Parameter]
    public bool Dismissible { get; set; } = true;

    /// <summary>
    /// Raised by Escape, a click outside and the close button, which leave the dialog open.
    /// It is for a form with changes to keep.
    /// The page closes it by turning <see cref="ModalBase.Open"/> false, after asking first when it has changes.
    /// </summary>
    [Parameter]
    public EventCallback OnDismiss { get; set; }

    /// <summary>
    /// Whether a click outside closes it; <c>false</c> where a stray click would lose more than what was typed.
    /// </summary>
    [Parameter]
    public bool ClosesOutside { get; set; } = true;

    private bool AsksFirst => Dismissible && OnDismiss.HasDelegate;

    // Read by overlay.js at Escape: "false" holds it, "ask" holds it for OnDismiss
    private string? DismissibleValue =>
        (Dismissible, AsksFirst) switch
        {
            (false, _) => "false",
            (true, true) => "ask",
            _ => null
        };

    // The browser closes the dialog itself unless the page asks first
    private string? CloseCommand =>
        AsksFirst
            ? null
            : "close";

    private string? CloseCommandFor =>
        AsksFirst
            ? null
            : DialogId;

    private Task DismissAsync() =>
        AsksFirst
            ? OnDismiss.InvokeAsync()
            : Task.CompletedTask;
}
