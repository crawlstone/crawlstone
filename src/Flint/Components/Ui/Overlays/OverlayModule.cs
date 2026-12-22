using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Flint.Components.Ui.Overlays;

/// <summary>
/// The C# side of wwwroot/js/overlay.js for one component, which disposes it with itself: opens and closes a modal
/// dialog, shows and hides a popover, reads whether a popover is open, moves focus into what opened and back from a
/// dismissed toast, and lets Escape hide a tooltip the pointer shows. Every call is a no-op when the element is
/// already in the asked state. The close and toggle events need no script, the component handles them as
/// <c>@onclose</c> and <c>@ontoggle</c> on the element.
/// </summary>
internal sealed class OverlayModule(IJSRuntime js) : IAsyncDisposable
{
    public const string ModulePath = "./js/overlay.js";

    private IJSObjectReference? _module;

    /// <summary>Opens a <c>dialog</c> element modally: in the top layer, the page inert, Escape closing it.</summary>
    public Task ShowModalAsync(ElementReference dialog) => InvokeVoidAsync("showModal", dialog);

    /// <summary>
    /// Closes a <c>dialog</c> element, which raises its <c>close</c> event and returns focus natively.
    /// </summary>
    public Task CloseAsync(ElementReference dialog) => InvokeVoidAsync("close", dialog);

    /// <summary>Shows a <c>popover</c> element, which raises its <c>toggle</c> event.</summary>
    public Task ShowPopoverAsync(ElementReference popover) => InvokeVoidAsync("showPopover", popover);

    /// <summary>
    /// Hides a <c>popover</c> element; focus inside it returns to where it was before the popover opened.
    /// </summary>
    public Task HidePopoverAsync(ElementReference popover) => InvokeVoidAsync("hidePopover", popover);

    /// <summary>
    /// Whether the popover shows now, for a <c>toggle</c> event, whose Blazor arguments carry no state; null when the
    /// browser could not be asked.
    /// </summary>
    public async Task<bool?> IsPopoverOpenAsync(ElementReference popover)
    {
        try
        {
            _module ??= await js.InvokeAsync<IJSObjectReference>("import", ModulePath);
            return await _module.InvokeAsync<bool>("isPopoverOpen", popover);
        }
        catch (Exception exception) when (exception is JSException or JSDisconnectedException)
        {
            // Best effort: the popover left with its component or the page with its circuit
            return null;
        }
    }

    /// <summary>
    /// Moves focus into an element that just opened, to its first control or else the element itself, unless an
    /// <c>autofocus</c> control inside has it already.
    /// </summary>
    public Task FocusInsideAsync(ElementReference element) => InvokeVoidAsync("focusInside", element);

    /// <summary>Closes the open popover once focus moves to an element outside it.</summary>
    public Task CloseOnFocusOutAsync(ElementReference popover) => InvokeVoidAsync("closeOnFocusOut", popover);

    /// <summary>Remembers where focus came from as it enters the region, for <see cref="ReturnFocusAsync"/>.</summary>
    public Task TrackFocusOriginAsync(ElementReference region) => InvokeVoidAsync("trackFocusOrigin", region);

    /// <summary>
    /// Returns focus to where it came from into the region, once the element inside that held it is gone.
    /// </summary>
    public Task ReturnFocusAsync(ElementReference region) => InvokeVoidAsync("returnFocus", region);

    /// <summary>
    /// Lets Escape hide every tooltip the pointer shows, wherever focus is (WCAG 1.4.13); the page needs it once, a
    /// second call does nothing.
    /// </summary>
    public Task DismissTooltipsOnEscapeAsync() => InvokeVoidAsync("dismissTooltipsOnEscape");

    private async Task InvokeVoidAsync(string identifier, params object[] arguments)
    {
        try
        {
            _module ??= await js.InvokeAsync<IJSObjectReference>("import", ModulePath);
            await _module.InvokeVoidAsync(identifier, arguments);
        }
        catch (Exception exception) when (exception is JSException or JSDisconnectedException)
        {
            // Best effort: the element left with its component or the page with its circuit, so nothing is to change
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is null) return;

        try
        {
            await _module.DisposeAsync();
        }
        catch (Exception exception) when (exception is JSException or JSDisconnectedException or TaskCanceledException)
        {
            // Best effort, the module is gone with the page either way
        }
    }
}
