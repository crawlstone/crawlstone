using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Flint.Components.Ui.Primitives;

/// <summary>
/// Keeps the page from scrolling on the keys a widget handles itself (Home, End, arrows), through the isolated module
/// keyboard.js: Blazor's <c>@onkeydown:preventDefault</c> cannot depend on the key. A component calls
/// <see cref="SetAsync"/> after rendering and disposes this with itself.
/// </summary>
internal sealed class PreventedKeys(IJSRuntime js) : IAsyncDisposable
{
    public const string ModulePath = "./js/keyboard.js";

    private IJSObjectReference? _module;

    private ElementReference? _element;

    private string? _keys;

    // Registers the keys on the element in place of what it held before, and does nothing when both are unchanged
    public async Task SetAsync(ElementReference element, IReadOnlyList<string> keys)
    {
        var joined = string.Join(' ', keys);
        if (_element?.Id == element.Id && _keys == joined) return;

        try
        {
            _module ??= await js.InvokeAsync<IJSObjectReference>("import", ModulePath);
            await _module.InvokeVoidAsync("preventKeys", element, keys);

            _element = element;
            _keys = joined;
        }
        catch (Exception exception) when (exception is JSException or JSDisconnectedException)
        {
            // Best effort: the widget works without it, only the page scrolls along with its keys
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is null) return;

        try
        {
            if (_element is { } element) await _module.InvokeVoidAsync("release", element);
            await _module.DisposeAsync();
        }
        catch (Exception exception) when (exception is JSException or JSDisconnectedException)
        {
            // Best effort, the listener is gone with the page either way
        }
    }
}
