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

    private const int MostTries = 5;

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

    /// <summary>Where the page is once the browser has heard of everything asked for.</summary>
    public string Latest =>
        _asked is [.., var last]
            ? last
            : _navigation.Uri;

    /// <summary>
    /// Filters by this value; an empty one takes the filter away. False when it was given up, as when somebody has
    /// gone on.
    /// </summary>
    public Task<bool> SetAsync(string name, string? value) =>
        ChangeAsync(new Dictionary<string, object?>
        {
            [name] = string.IsNullOrEmpty(value) ? null : value
        });

    public Task<bool> ClearAsync(params IEnumerable<string> names) =>
        ChangeAsync(names.ToDictionary(name => name, object? (_) => null));

    /// <summary>
    /// Goes to an address the page made itself, another page's too, as a step of its own unless it replaces this one.
    /// False when somebody has gone on.
    /// </summary>
    public async Task<bool> GoToAsync(string address, bool replaces = false)
    {
        var from = Latest;
        var to = _navigation.ToAbsoluteUri(address).AbsoluteUri;
        if (to == from) return true;

        var isMade = await AskAsync(from, to, replaces);
        if (!isMade) _asked.Remove(to);

        return isMade;
    }

    private async Task<bool> ChangeAsync(Dictionary<string, object?> filters, int tries = 1)
    {
        var from = Latest;
        var to = _navigation.GetUriWithQueryParameters(from, filters);
        if (to == from) return true;

        if (await AskAsync(from, to, replaces: true)) return true;
        if (_disposed) return false;

        // Something else came first: the change goes on top of it, unless it led to another page
        _asked.Remove(to);
        return tries < MostTries && IsSamePage(from, Latest) && await ChangeAsync(filters, tries + 1);
    }

    private async Task<bool> AskAsync(string from, string to, bool replaces)
    {
        _asked.Add(to);
        var (_, isMade) = await _browser.InvokeAsync<bool?>("go", from, to, replaces);
        if (isMade is { } known) return known;
        if (_disposed) return false;

        // Without its script the page goes there all the same
        _navigation.NavigateTo(to, replaces);
        return true;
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
