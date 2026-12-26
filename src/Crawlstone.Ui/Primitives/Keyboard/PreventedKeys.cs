using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Ui.Primitives.Keyboard;

// Keeps the page from scrolling on a widget's own keys, as Blazor's preventDefault cannot depend on the key
internal sealed class PreventedKeys(IJSRuntime js) : JsModule(js, ModulePath)
{
    public const string ModulePath = "./_content/Crawlstone.Ui/js/keyboard.js";

    private ElementReference? _element;

    private string? _keys;

    // Registers the keys on the element in place of what it held before, and does nothing when both are unchanged
    public async Task SetAsync(ElementReference element, IReadOnlyList<string> keys)
    {
        var joined = string.Join(' ', keys);
        if (_element?.Id == element.Id && _keys == joined) return;

        // Set before the call, so a disposal while it runs still releases the element
        _element = element;
        _keys = joined;
        if (!await InvokeVoidAsync("preventKeys", element, keys)) _keys = null;
    }

    protected override async ValueTask ReleaseAsync(IJSObjectReference module)
    {
        if (_element is { } element) await CallOnReleaseAsync(module, "release", element);
    }
}
