using Flint.Components.Ui.Primitives;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;

namespace Flint.Components.Ui.Forms;

/// <summary>
/// The filters a page holds in the query of its address. <see cref="NavigationManager.Uri"/> tells of a change only
/// once the browser answered it, so the next change builds on the address asked for last, and filters just cleared
/// don't come back. The browser makes a change only while it still shows the address the change was made for, so
/// nobody who has pressed a link is led back. A page makes one for itself and disposes it.
/// </summary>
internal sealed class FilterAddress : IAsyncDisposable
{
    public const string ModulePath = "./js/filter-address.js";

    private readonly NavigationManager _navigation;

    private readonly JsModule _browser;

    // Asked for and not answered by the browser yet, oldest first
    private readonly List<string> _asked = [];

    private bool _disposed;

    public FilterAddress(NavigationManager navigation, IJSRuntime js)
    {
        _navigation = navigation;
        _browser = new JsModule(js, ModulePath);
        _navigation.LocationChanged += Follow;
    }

    private string Latest =>
        _asked is [.., var last]
            ? last
            : _navigation.Uri;

    /// <summary>Filters by this value; an empty one takes the filter away.</summary>
    public Task SetAsync(string name, string? value) =>
        ChangeAsync(new Dictionary<string, object?>
        {
            [name] = string.IsNullOrEmpty(value) ? null : value
        });

    public Task ClearAsync(params IEnumerable<string> names) =>
        ChangeAsync(names.ToDictionary(name => name, object? (_) => null));

    private async Task ChangeAsync(Dictionary<string, object?> filters)
    {
        var from = Latest;
        var to = _navigation.GetUriWithQueryParameters(from, filters);
        if (to == from) return;

        _asked.Add(to);
        var (_, isMade) = await _browser.InvokeAsync<bool?>("replace", from, to);
        if (_disposed || isMade is true) return;

        // Without its script the page filters all the same
        if (isMade is null)
        {
            _navigation.NavigateTo(to, replace: true);
            return;
        }

        // A link to the same page came first: the change goes on top of it, as the field still shows it
        _asked.Remove(to);
        if (Latest != from && IsSamePage(from, Latest)) await ChangeAsync(filters);
    }

    // The answered address goes, and with it the ones before, which it overtook; an unknown one is a link's
    private void Follow(object? sender, LocationChangedEventArgs args)
    {
        var answered = _asked.IndexOf(args.Location);
        var overtaken = answered < 0
            ? _asked.Count
            : answered + 1;

        _asked.RemoveRange(0, overtaken);
    }

    private static bool IsSamePage(string one, string other) =>
        new Uri(one).AbsolutePath == new Uri(other).AbsolutePath;

    public ValueTask DisposeAsync()
    {
        _disposed = true;
        _navigation.LocationChanged -= Follow;

        return _browser.DisposeAsync();
    }
}
