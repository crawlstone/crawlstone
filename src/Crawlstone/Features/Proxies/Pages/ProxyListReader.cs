using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Proxies;
using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Features.Proxies.Pages;

// Reads a pasted list as a stream: as an event's value it would be too big for one message of the circuit
internal sealed class ProxyListReader(IJSRuntime js)
    : JsModule(js, "./Features/Proxies/Pages/ProxyImporter.razor.js")
{
    public async Task<IJSStreamReference?> ReadAsync(ElementReference textarea)
    {
        var (_, stream) = await InvokeAsync<IJSStreamReference>("read", textarea);
        return stream;
    }
}
