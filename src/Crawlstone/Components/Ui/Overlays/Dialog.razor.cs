using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Ui.Overlays;

/// <summary>
/// A modal dialog centered over the page, for a short task or a confirm; a destructive confirm names the effect in
/// its title and confirms with a <c>ButtonVariant.Destructive</c> button that says the same.
/// </summary>
public partial class Dialog() : ModalBase("dialog")
{
    [Parameter]
    public DialogSize Size { get; set; } = DialogSize.Default;

    /// <summary>
    /// Opens with the focus on the close button, for a dialog that only informs, where a key pressed right away must
    /// not work a control in the body.
    /// </summary>
    [Parameter]
    public bool FocusClose { get; set; }

    /// <summary>
    /// False while the dialog's action runs: the close button is disabled and overlay.js holds Escape, so a pending
    /// destructive action keeps its dialog, as its cancel button is disabled meanwhile. A browser that closes it anyway
    /// raises <see cref="ModalBase.OpenChanged"/>, which the page may decline by keeping <see cref="ModalBase.Open"/>.
    /// </summary>
    [Parameter]
    public bool Dismissible { get; set; } = true;

    /// <summary>
    /// Set for a form whose changes closing would lose: Escape and the close button raise it and leave the dialog open,
    /// and the page closes it by turning <see cref="ModalBase.Open"/> false, after asking first when it has changes.
    /// </summary>
    [Parameter]
    public EventCallback OnDismiss { get; set; }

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
