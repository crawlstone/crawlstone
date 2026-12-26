using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Ui.Primitives.Pointer;

// Tells which list option the pointer is on, only on a change, as a Blazor handler would send every move
internal sealed class PointerHighlight(IJSRuntime js, PointerTarget target) : JsModule(js, ModulePath)
{
    public const string ModulePath = "./_content/Crawlstone.Ui/js/pointer.js";

    private DotNetObjectReference<PointerTarget>? _target;

    private ElementReference? _list;

    // Watches the list, in place of the one watched before; does nothing for the same element
    public async Task WatchAsync(ElementReference list)
    {
        if (_list?.Id == list.Id) return;

        _target ??= DotNetObjectReference.Create(target);
        var previous = _list;
        // Set before the call, so a disposal while it runs still releases the list
        _list = list;
        if (!await InvokeVoidAsync("watch", list, _target, target.Left is not null)) _list = previous;
    }

    protected override async ValueTask ReleaseAsync(IJSObjectReference module)
    {
        if (_list is { } list) await CallOnReleaseAsync(module, "release", list);
        _target?.Dispose();
    }
}
