using Crawlstone.Playground.Addresses;
using Crawlstone.Playground.Drafts;

namespace Crawlstone.Components.Playground;

public partial class PlaygroundPage
{
    // Addresses this page wrote and has not heard back of; a newer draft must not give way to them
    private readonly List<string> _written = [];

    // Only the shown tab's draft stands in an address, so the other one stays as it is
    private void Load(Uri address)
    {
        var loaded = PlaygroundAddress.Read(address);
        _tab = loaded.Tab;

        if (IsShown(loaded)) return;

        switch (loaded.Tab)
        {
            case PlaygroundTab.Search:
                _search = loaded.Search;
                _searchRun.Clear();
                break;

            case PlaygroundTab.Crawl:
                _crawl = loaded.Crawl;
                _crawlRun.Clear();
                break;

            default:
                _scrape = loaded.Scrape;
                _scrapeRun.Clear();
                break;
        }
    }

    // The way back keeps its result; a bare address starts anew, since a draft no address can hold writes one too
    private bool IsShown(PlaygroundAddress loaded)
    {
        var address = loaded.Write(out _);
        var bare = new PlaygroundAddress(loaded.Tab, new(), new(), new()).Write(out _);
        var shown = new PlaygroundAddress(loaded.Tab, _scrape, _search, _crawl).Write(out _);

        return address == shown && address != bare;
    }

    // The answered address goes, and with it the ones before, which it overtook
    private bool IsOwn(string address)
    {
        var answered = _written.IndexOf(address);
        if (answered < 0) return false;

        _written.RemoveRange(0, answered + 1);
        return true;
    }

    private async Task WriteAddressAsync(bool isStep = false)
    {
        StopWriting();

        // Its timer may have fired as somebody left, who must not be brought back
        if (_isLeft || new Uri(Navigation.Uri).AbsolutePath != PlaygroundAddress.Path) return;

        var written = new PlaygroundAddress(_tab, _scrape, _search, _crawl).Write(out var isComplete);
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
}
