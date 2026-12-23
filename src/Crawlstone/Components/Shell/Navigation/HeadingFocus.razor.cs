using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crawlstone.Components.Shell.Navigation;

/// <summary>
/// Moves the focus to the heading of a page somebody arrives at, so a screen reader says where they are: another page,
/// or another route value of it, never a change of the query. A step a page takes on its own is no arrival, and
/// somebody already typing in the page keeps the focus.
/// </summary>
public sealed partial class HeadingFocus : IAsyncDisposable
{
    private BrowserModule? _browser;

    private Type? _page;

    private KeyValuePair<string, object?>[] _values = [];

    // The address a page is on its way to by itself
    private string? _step;

    private bool _isDue;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Parameter, EditorRequired]
    public Microsoft.AspNetCore.Components.RouteData RouteData { get; set; } = null!;

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>The next arrival at this address is the page's own step, which leaves the focus where it is.</summary>
    public void StaysFor(string address) => _step = Navigation.ToAbsoluteUri(address).AbsoluteUri;

    protected override void OnParametersSet()
    {
        KeyValuePair<string, object?>[] values =
            [.. RouteData.RouteValues.OrderBy(value => value.Key, StringComparer.Ordinal)];
        var isElsewhere = RouteData.PageType != _page || !values.SequenceEqual(_values);
        _page = RouteData.PageType;
        _values = values;

        if (isElsewhere && Navigation.Uri != _step) _isDue = true;
        _step = null;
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
