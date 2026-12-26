using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Proxies;
using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Components.Proxies;

// The page's own focus moves, which need the DOM
internal sealed class ProxiesScript(IJSRuntime js) : JsModule(js, ModulePath)
{
    public const string ModulePath = "./Components/Proxies/ProxiesPage.razor.js";

    public Task FocusSearchAsync(ElementReference filters) => InvokeVoidAsync("focusSearch", filters);
}
