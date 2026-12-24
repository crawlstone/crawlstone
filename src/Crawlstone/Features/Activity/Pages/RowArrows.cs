using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Activity;
using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Features.Activity.Pages;

// The isolated row-arrows.js of one table, imported on first use and released with its page
internal sealed class RowArrows(IJSRuntime js) : JsModule(js, ModulePath)
{
    public const string ModulePath = "./js/row-arrows.js";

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
