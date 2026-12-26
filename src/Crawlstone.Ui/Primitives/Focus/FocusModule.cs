using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Ui.Primitives.Focus;

/// <summary>
/// The C# side of wwwroot/js/focus.js for one component, which disposes it with itself.
/// It moves focus after a round trip without taking it from somebody who has gone on meanwhile.
/// </summary>
public sealed class FocusModule(IJSRuntime js) : JsModule(js, ModulePath)
{
    public const string ModulePath = "./_content/Crawlstone.Ui/js/focus.js";

    /// <summary>
    /// Focuses the target if the focus is within <paramref name="home"/>, above it, or nowhere; no target, no move.
    /// </summary>
    public async ValueTask FocusFromAsync(ElementReference home, ElementReference? target)
    {
        if (target is { } element) await InvokeVoidAsync("focusFrom", home, element);
    }

    /// <summary>
    /// Focuses the first invalid control within the form.
    /// </summary>
    public async ValueTask FocusInvalidAsync(ElementReference form) => await InvokeVoidAsync("focusInvalid", form);
}
