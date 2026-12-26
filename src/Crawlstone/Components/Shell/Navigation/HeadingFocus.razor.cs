using Crawlstone.Common.Browser;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Components.Shell.Navigation;

/// <summary>
/// Moves the focus to the heading of a page somebody arrives at, so a screen reader says where they are: another page,
/// or another route value of it, never a change of the query. Somebody already
/// typing in the page keeps the focus.
/// </summary>
public sealed partial class HeadingFocus : IAsyncDisposable
{
    private BrowserModule? _browser;

    private Type? _page;

    private KeyValuePair<string, object?>[] _values = [];

    private bool _isDue;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [Parameter, EditorRequired]
    public Microsoft.AspNetCore.Components.RouteData RouteData { get; set; } = null!;

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    protected override void OnParametersSet()
    {
        KeyValuePair<string, object?>[] values =
            [.. RouteData.RouteValues.OrderBy(value => value.Key, StringComparer.Ordinal)];
        var isElsewhere = RouteData.PageType != _page || !values.SequenceEqual(_values);
        _page = RouteData.PageType;
        _values = values;

        if (isElsewhere) _isDue = true;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_isDue) return;

        _isDue = false;
        _browser ??= new BrowserModule(JS);
        await _browser.InvokeVoidAsync("focusHeading");
    }

    public ValueTask DisposeAsync() => _browser?.DisposeAsync() ?? ValueTask.CompletedTask;
}
