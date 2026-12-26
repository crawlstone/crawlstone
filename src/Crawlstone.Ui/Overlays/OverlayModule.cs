using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Ui.Overlays;

// The C# side of wwwroot/js/overlay.js for one component; a call is a no-op when the element is already in that state
internal sealed class OverlayModule(IJSRuntime js) : JsModule(js, ModulePath)
{
    public const string ModulePath = "./_content/Crawlstone.Ui/js/overlay.js";

    // Opens a `dialog` element modally: in the top layer, the page inert, Escape closing it
    public Task ShowModalAsync(ElementReference dialog) => InvokeVoidAsync("showModal", dialog);

    // Closes a `dialog` element, which raises its `close` event and returns focus natively
    public Task CloseAsync(ElementReference dialog) => InvokeVoidAsync("close", dialog);

    // Shows a `popover` element, which raises its `toggle` event
    public Task ShowPopoverAsync(ElementReference popover) => InvokeVoidAsync("showPopover", popover);

    // Hides a `popover` element; focus inside it returns to where it was before the popover opened
    public Task HidePopoverAsync(ElementReference popover) => InvokeVoidAsync("hidePopover", popover);

    // Null when the browser could not be asked; Blazor's toggle event arguments carry no state, so this asks
    public async Task<bool?> IsPopoverOpenAsync(ElementReference popover)
    {
        var (ran, open) = await InvokeAsync<bool>("isPopoverOpen", popover);
        return ran
            ? open
            : null;
    }

    // Focuses the first control or else the element itself, unless an autofocus control inside has the focus already
    public Task FocusInsideAsync(ElementReference element) => InvokeVoidAsync("focusInside", element);

    // ArrowDown or ArrowUp on any control of the root outside the popover shows it; a second call does nothing
    public Task OpenOnArrowsAsync(ElementReference root, ElementReference popover) =>
        InvokeVoidAsync("openOnArrows", root, popover);

    // Closes the open popover once focus moves to an element outside it
    public Task CloseOnFocusOutAsync(ElementReference popover) => InvokeVoidAsync("closeOnFocusOut", popover);

    // Remembers where focus came from as it enters the region, for `ReturnFocusAsync`
    public Task TrackFocusOriginAsync(ElementReference region) => InvokeVoidAsync("trackFocusOrigin", region);

    // Returns focus to where it came from into the region, once the element inside that held it is gone
    public Task ReturnFocusAsync(ElementReference region) => InvokeVoidAsync("returnFocus", region);

    // WCAG 1.4.13: Escape hides every tooltip the pointer shows; once per page, a second call does nothing
    public Task DismissTooltipsOnEscapeAsync() => InvokeVoidAsync("dismissTooltipsOnEscape");
}
