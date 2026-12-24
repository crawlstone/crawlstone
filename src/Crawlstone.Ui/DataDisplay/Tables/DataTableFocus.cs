using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Ui.DataDisplay.Tables;

// Keeps the focus among the rows while they move and leave, by data-table.js
internal sealed class DataTableFocus(IJSRuntime js) : JsModule(js, ModulePath)
{
    public const string ModulePath = "./_content/Crawlstone.Ui/js/data-table.js";

    private ElementReference? _box;

    public async Task WatchAsync(ElementReference box)
    {
        if (_box?.Id == box.Id) return;

        _box = box;
        await InvokeVoidAsync("watch", box);
    }

    protected override async ValueTask ReleaseAsync(IJSObjectReference module)
    {
        if (_box is { } box) await CallOnReleaseAsync(module, "release", box);
    }
}
