using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Common.Browser;

// The shell's script: what only the browser knows, and focus kept inside the content while the shell lives
internal sealed class BrowserModule(IJSRuntime js) : JsModule(js, ModulePath)
{
    public const string ModulePath = "./js/browser.js";

    private IJSObjectReference? _keeper;

    public async Task KeepFocusAsync(ElementReference main)
    {
        var (_, keeper) = await InvokeAsync<IJSObjectReference>("keepFocus", main);
        _keeper = keeper;
    }

    protected override async ValueTask ReleaseAsync(IJSObjectReference module)
    {
        if (_keeper is not { } keeper) return;

        await CallOnReleaseAsync(keeper, "stop");
        await keeper.DisposeAsync();
    }
}
