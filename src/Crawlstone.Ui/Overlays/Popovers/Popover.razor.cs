namespace Crawlstone.Ui.Overlays.Popovers;

/// <summary>
/// A non-modal panel beside its trigger, for details or a few controls on demand.
/// Opening moves focus into it, and closing returns focus to the trigger.
/// Focus moving out of it closes it.
/// </summary>
public partial class Popover() : PopoverBase("popover")
{
    protected override string PopupRole => "dialog";

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (firstRender) await CloseOnFocusOutAsync();
    }

    protected override async Task OnPopupToggledAsync(bool open)
    {
        if (open) await FocusInsidePopupAsync();
    }
}
