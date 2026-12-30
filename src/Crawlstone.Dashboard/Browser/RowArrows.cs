using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Dashboard.Browser;

// The arrow keys of one table's row buttons through row-arrows.js, released with its page
public sealed class RowArrows(IJSRuntime js) : JsModule(js, ModulePath)
{
    public const string ModulePath = "./_content/Crawlstone.UiDashboard/js/row-arrows.js";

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
