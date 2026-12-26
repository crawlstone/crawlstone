using Crawlstone.Components.Playground;
using Crawlstone.Engine.Features;
using Crawlstone.Ui.Primitives;
using Microsoft.JSInterop;

namespace Crawlstone.Playground.Browser;

/// <summary>Puts the focus on an element that the next render brings.</summary>
internal sealed class PageFocus(IJSRuntime js) : JsModule(js, ModulePath)
{
    public const string ModulePath = "./Components/Playground/PlaygroundPage.razor.js";

    public const string MainField = ".bar input";

    public const string StartButton = ".bar-start";

    public const string FirstWrongField = ".pane [aria-invalid=\"true\"]";

    private string? _next;

    public void Request(string selector) => _next = selector;

    /// <summary>To be called after each render.</summary>
    public async Task ApplyAsync()
    {
        if (_next is not { } selector) return;

        _next = null;
        await InvokeVoidAsync("focusFirst", selector);
    }
}
