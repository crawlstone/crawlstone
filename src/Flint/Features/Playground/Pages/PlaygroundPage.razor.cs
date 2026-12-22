using Flint.Features.Playground.Addresses;
using Flint.Features.Playground.Drafts;
using Flint.Features.Playground.Results;
using Flint.Features.Playground.Runs;
using Flint.Features.Scraping;
using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Callers;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Routing;

namespace Flint.Features.Playground.Pages;

/// <summary>
/// Tries a scrape or a search as the signed-in person. The page's address holds the request, but opening one never
/// runs it: a link somebody sends must not make Flint visit a site.
/// </summary>
public sealed partial class PlaygroundPage : IDisposable
{
    private static readonly TimeSpan WritingPause = TimeSpan.FromMilliseconds(400);

    // Addresses this page wrote and has not heard back of; a newer draft must not give way to them
    private readonly Queue<string> _written = [];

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

    [CascadingParameter]
    private Task<AuthenticationState> Authentication { get; set; } = null!;

    protected override async Task OnInitializedAsync()
    {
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

        if (loaded.Tab is PlaygroundTab.Search) _search = loaded.Search;
        else _scrape = loaded.Scrape;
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
            StateHasChanged();
        });
    }

    // The answered address goes, and with it the ones before, which it overtook
    private bool IsOwn(string address)
    {
        if (!_written.Contains(address)) return false;

        while (_written.Dequeue() != address)
        {
        }

        return true;
    }

    private void ShowTab(string name)
    {
        _tab = Enum.Parse<PlaygroundTab>(name);
        WriteAddress();
    }

    private void ScrapeHit(string address)
    {
        _scrape = new ScrapeDraft
        {
            Url = address
        };

        ShowTab(nameof(PlaygroundTab.Scrape));
    }

    // Once the typing pauses: each write is a navigation
    private Task ChangedAsync()
    {
        StopWriting();
        _writing = Time.CreateTimer(
            _ => _ = InvokeAsync(WriteAddress), state: null, WritingPause, Timeout.InfiniteTimeSpan);

        return Task.CompletedTask;
    }

    private void WriteAddress()
    {
        StopWriting();

        // Its timer may have fired as somebody left, who must not be brought back
        if (_isLeft || new Uri(Navigation.Uri).AbsolutePath != PlaygroundAddress.Path) return;

        var written = new PlaygroundAddress(_tab, _scrape, _search).Write(out var isComplete);
        var address = Navigation.ToAbsoluteUri(written).AbsoluteUri;

        _isTooLong = !isComplete;
        if (address != Navigation.Uri)
        {
            _written.Enqueue(address);
            Navigation.NavigateTo(address, replace: true);
        }

        StateHasChanged();
    }

    private void StopWriting()
    {
        _writing?.Dispose();
        _writing = null;
    }

    public void Dispose()
    {
        _isLeft = true;
        Navigation.LocationChanged -= FollowAddress;
        StopWriting();
        _scrapeRun?.Dispose();
        _searchRun?.Dispose();
    }
}
