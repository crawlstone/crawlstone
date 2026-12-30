using Crawlstone.Dashboard.Components.Playground;
using Crawlstone.Ui.Primitives;
using Microsoft.JSInterop;

namespace Crawlstone.Dashboard.Playground.Browser;

// Puts the focus on an element that the next render brings
internal sealed class PageFocus(IJSRuntime js) : JsModule(js, ModulePath)
{
    public const string ModulePath = "./_content/Crawlstone.UiDashboard/Components/Playground/PlaygroundBoard.razor.js";

    public const string MainField = ".bar input";

    public const string StartButton = ".bar-start";

    public const string OptionsButton = ".bar-options";

    public const string FirstWrongField = ".pane [aria-invalid=\"true\"]";

    private string? _next;

    public void Request(string selector) => _next = selector;

    // To be called after each render
    public async Task ApplyAsync()
    {
        if (_next is not { } selector) return;

        _next = null;
        await InvokeVoidAsync("focusFirst", selector);
    }
}
