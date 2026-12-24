using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Ui.Primitives.Pointer;

/// <summary>
/// Tells a component which option of its list the pointer is on, through pointer.js, which calls only when that
/// changes: a Blazor pointer handler would send every move over the circuit. An option carries its place in
/// <c>data-option</c> and says it is highlighted with <c>data-active="true"</c> or by having focus.
/// </summary>
internal sealed class PointerHighlight(IJSRuntime js, PointerTarget target) : JsModule(js, ModulePath)
{
    public const string ModulePath = "./_content/Crawlstone.Ui/js/pointer.js";

    private DotNetObjectReference<PointerTarget>? _target;

    private ElementReference? _list;

    /// <summary>Watches the list, in place of the one watched before; does nothing for the same element.</summary>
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
