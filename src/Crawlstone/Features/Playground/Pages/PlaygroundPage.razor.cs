using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Features.Playground.Addresses;
using Crawlstone.Features.Playground.Drafts;
using Crawlstone.Features.Playground.Results;
using Crawlstone.Features.Playground.Runs;
using Crawlstone.Ui.Forms.Filters;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;

namespace Crawlstone.Features.Playground.Pages;

/// <summary>
/// Tries a scrape or a search as the signed-in person. The page's address holds the request, but opening one never
/// runs it: a link somebody sends must not make Crawlstone visit a site.
/// </summary>
public sealed partial class PlaygroundPage : IAsyncDisposable
{
    private static readonly TimeSpan WritingPause = TimeSpan.FromMilliseconds(400);

    // Addresses this page wrote and has not heard back of; a newer draft must not give way to them
    private readonly List<string> _written = [];

    private FilterAddress _address = null!;

    private PlaygroundRun<ScrapeResult> _scrapeRun = null!;

    private PlaygroundRun<AnsweredSearch> _searchRun = null!;

    private ScrapeDraft _scrape = new();

    private SearchDraft _search = new();

    private PlaygroundTab _tab;

    private Caller? _caller;

    private ITimer? _writing;

    private bool _isTooLong;

    private bool _isLeft;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private TimeProvider Time { get; set; } = null!;

    [Inject]
    private ILogger<PlaygroundPage> Logger { get; set; } = null!;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [CascadingParameter]
    private Task<AuthenticationState> Authentication { get; set; } = null!;

    private PageFocus Focus => field ??= new(JS);

    protected override Task OnAfterRenderAsync(bool firstRender) => Focus.ApplyAsync();

    protected override async Task OnInitializedAsync()
    {
        _address = new FilterAddress(Navigation, JS, Time);
        _scrapeRun = new PlaygroundRun<ScrapeResult>(InvokeAsync, StateHasChanged, Time, Logger);
        _searchRun = new PlaygroundRun<AnsweredSearch>(InvokeAsync, StateHasChanged, Time, Logger);
        Load(new Uri(Navigation.Uri));
        Navigation.LocationChanged += FollowAddress;

        var state = await Authentication;
        _caller = state.User.Caller;
    }

    // Only the shown tab's draft stands in an address, so the other one stays as it is
    private void Load(Uri address)
    {
        var loaded = PlaygroundAddress.Read(address);
        _tab = loaded.Tab;

        if (IsShown(loaded)) return;

        if (loaded.Tab is PlaygroundTab.Search)
        {
            _search = loaded.Search;
            _searchRun.Clear();
        }
        else
        {
            _scrape = loaded.Scrape;
            _scrapeRun.Clear();
        }
    }

    // The way back keeps its result; a bare address starts anew, since a draft no address can hold writes one too
    private bool IsShown(PlaygroundAddress loaded)
    {
        var address = loaded.Write(out _);
        var bare = new PlaygroundAddress(loaded.Tab, new ScrapeDraft(), new SearchDraft()).Write(out _);
        var shown = new PlaygroundAddress(loaded.Tab, _scrape, _search).Write(out _);

        return address == shown && address != bare;
    }

    // "New scrape", the way back or a link within the dashboard, while the page is already open
    private void FollowAddress(object? sender, LocationChangedEventArgs args)
    {
        var address = new Uri(args.Location);
        if (address.AbsolutePath != PlaygroundAddress.Path || IsOwn(args.Location)) return;

        _ = InvokeAsync(() =>
        {
            StopWriting();
            Load(address);
            Focus.Request(PageFocus.MainField);
            StateHasChanged();
        });
    }

    // The answered address goes, and with it the ones before, which it overtook
    private bool IsOwn(string address)
    {
        var answered = _written.IndexOf(address);
        if (answered < 0) return false;

        _written.RemoveRange(0, answered + 1);
        return true;
    }

    private Task ShowTabAsync(string name)
    {
        _tab = Enum.Parse<PlaygroundTab>(name);
        return WriteAddressAsync();
    }

    // A step of its own in the history, so the way back leads to the hits
    private Task ScrapeHitAsync(string address)
    {
        _tab = PlaygroundTab.Scrape;
        _scrape = new ScrapeDraft
        {
            Url = address
        };

        _scrapeRun.Clear();
        Focus.Request(PageFocus.MainField);
        return WriteAddressAsync(isStep: true);
    }

    // Once the typing pauses: each write is a navigation
    private Task ChangedAsync()
    {
        StopWriting();
        _writing = Time.CreateTimer(
            _ => _ = InvokeAsync(() => WriteAddressAsync()), state: null, WritingPause, Timeout.InfiniteTimeSpan);

        return Task.CompletedTask;
    }

    private async Task WriteAddressAsync(bool isStep = false)
    {
        StopWriting();

        // Its timer may have fired as somebody left, who must not be brought back
        if (_isLeft || new Uri(Navigation.Uri).AbsolutePath != PlaygroundAddress.Path) return;

        var written = new PlaygroundAddress(_tab, _scrape, _search).Write(out var isComplete);
        var address = Navigation.ToAbsoluteUri(written).AbsoluteUri;

        _isTooLong = !isComplete;
        StateHasChanged();
        if (address == _address.Latest) return;

        // Refused, somebody has gone on and no answer comes
        _written.Add(address);
        if (!await _address.GoToAsync(address, replaces: !isStep)) _written.Remove(address);
    }

    private void StopWriting()
    {
        _writing?.Dispose();
        _writing = null;
    }

    public async ValueTask DisposeAsync()
    {
        _isLeft = true;
        Navigation.LocationChanged -= FollowAddress;
        StopWriting();
        _scrapeRun?.Dispose();
        _searchRun?.Dispose();
        if (_address is not null) await _address.DisposeAsync();
        await Focus.DisposeAsync();
    }
}
