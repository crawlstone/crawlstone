namespace Crawlstone.Components.Ui.Overlays;

/// <summary>
/// A non-modal panel beside its trigger, for details or a few controls on demand. Opening it moves focus into it, to
/// an <c>autofocus</c> element, its first control or the panel itself, as Radix does; closing returns focus to the
/// trigger, and focus moving out of it closes it.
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
