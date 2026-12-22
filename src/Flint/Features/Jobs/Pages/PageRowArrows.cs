using Flint.Components.Ui.Primitives;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Flint.Features.Jobs.Pages;

// The arrow keys between the rows of the pages table
internal sealed class PageRowArrows(IJSRuntime js) : JsModule(js, ModulePath)
{
    private const string ModulePath = "./js/row-arrows.js";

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
