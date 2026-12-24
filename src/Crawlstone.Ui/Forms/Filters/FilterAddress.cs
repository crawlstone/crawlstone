using Crawlstone.Ui.Primitives;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;

namespace Crawlstone.Ui.Forms.Filters;

/// <summary>
/// The filters a page holds in the query of its address. <see cref="NavigationManager.Uri"/> tells of a change only
/// once the browser answered it, so the next change builds on the address asked for last, and filters just cleared
/// don't come back. The browser makes a change only while it still shows the address the change was made for, so
/// nobody who has pressed a link is led back. A page makes one for itself and disposes it.
/// </summary>
public sealed class FilterAddress : IAsyncDisposable
{
    public const string ModulePath = "./_content/Crawlstone.Ui/js/filter-address.js";

    private const int MostTries = 5;

    // The script answers within its two waits of 5 seconds each, so after this the line has lost the call
    private static readonly TimeSpan Lost = TimeSpan.FromSeconds(12);

    private readonly NavigationManager _navigation;

    private readonly IJSRuntime _js;

    private readonly TimeProvider _time;

    private JsModule _browser;

    // Asked for and not answered by the browser yet, oldest first
    private readonly List<string> _asked = [];

    // Where the browser was last heard to be, from which what is asked for goes on
    private string? _standing;

    private bool _disposed;

    public FilterAddress(NavigationManager navigation, IJSRuntime js, TimeProvider time)
    {
        _navigation = navigation;
        _js = js;
        _time = time;
        _browser = new JsModule(js, ModulePath);
        _navigation.LocationChanged += Follow;
    }

    /// <summary>Where the page is once the browser has heard of everything asked for.</summary>
    public string Latest =>
        _asked is [.., var last] && !HasLeft
            ? last
            : _navigation.Uri;

    // A link's page is rendered before this hears of the link, and what was asked before it counts no more
    private bool HasLeft => _navigation.Uri != _standing && !_asked.Contains(_navigation.Uri);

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
        if (to == from && _asked.Count == 0) return true;

        return await AskAsync(from, to, replaces) is true;
    }

    private async Task<bool> ChangeAsync(Dictionary<string, object?> filters, int tries = 1)
    {
        var from = Latest;
        var to = _navigation.GetUriWithQueryParameters(from, filters);
        if (to == from && _asked.Count == 0) return true;

        if (await AskAsync(from, to, replaces: true) is not { } isMade) return false;
        if (isMade) return true;

        // Something else came first: the change goes on top of it, unless it led to another page
        return tries < MostTries && IsSamePage(from, Latest) && await ChangeAsync(filters, tries + 1);
    }

    // Null for what the line has lost or a page that is gone, where trying again is no use
    private async Task<bool?> AskAsync(string from, string to, bool replaces)
    {
        // Asked for already, it is asked again, in case the line lost the call
        if (to != from)
        {
            if (HasLeft) _asked.Clear();
            if (_asked.Count == 0) _standing = _navigation.Uri;
            _asked.Add(to);
        }

        var browser = _browser;
        bool? isMade;
        try
        {
            (_, isMade) = await browser.InvokeAsync<bool?>("go", from, to, replaces).WaitAsync(Lost, _time);
        }
        catch (TimeoutException)
        {
            GiveUpLost(to, browser);
            return null;
        }

        if (isMade is true) return true;
        if (_disposed) return null;
        if (isMade is false)
        {
            Forget(to);
            return false;
        }

        // Without its script the page goes there all the same
        _navigation.NavigateTo(to, replace: replaces);
        return true;
    }

    // An unknown address is a link's
    private void Follow(object? sender, LocationChangedEventArgs args)
    {
        if (_asked.Contains(args.Location)) Forget(args.Location);
        else if (args.Location != _standing) _asked.Clear();

        _standing = args.Location;
    }

    // The browser takes them in order: with one the ones before are settled too, or their call got lost on the way
    private void Forget(string address) => _asked.RemoveRange(0, _asked.IndexOf(address) + 1);

    // The script may be what got lost, and a call to it would wait for it in vain
    private void GiveUpLost(string address, JsModule browser)
    {
        Forget(address);
        if (_disposed || browser != _browser) return;

        _ = _browser.DisposeAsync();
        _browser = new JsModule(_js, ModulePath);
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
