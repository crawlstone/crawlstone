using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Features.Jobs.Pages;

// The arrow keys of one table through the shared row-arrows.js, released with its page
internal sealed class JobRowArrows(IJSRuntime js) : JsModule(js, ModulePath)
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
