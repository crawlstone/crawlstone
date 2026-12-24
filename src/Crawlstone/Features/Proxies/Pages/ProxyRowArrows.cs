using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Proxies;
using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Features.Proxies.Pages;

// The arrow keys of the table's row buttons, by the shared row-arrows.js
internal sealed class ProxyRowArrows(IJSRuntime js) : JsModule(js, "./js/row-arrows.js")
{
    private ElementReference? _table;

    public async Task WatchAsync(ElementReference table)
    {
        if (_table?.Id == table.Id) return;

        _table = table;
        await InvokeVoidAsync("watch", table);
    }

    protected override async ValueTask ReleaseAsync(IJSObjectReference module)
    {
        if (_table is { } table) await CallOnReleaseAsync(module, "release", table);
    }
}
