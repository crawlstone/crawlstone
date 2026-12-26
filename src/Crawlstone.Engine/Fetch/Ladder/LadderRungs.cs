using Crawlstone.Engine.Fetch.Chrome;
using Crawlstone.Engine.Fetch.Http;
using Crawlstone.Engine.Fetch.Visits;

namespace Crawlstone.Engine.Fetch.Ladder;

// What carries out each rung; a proxied one differs by its egress only
internal sealed class LadderRungs(HttpRung http, BrowserRung browser, BrowserPool pool)
{
    public bool HasBrowser => pool.IsAvailable;

    public IFetchRung Of(FetchRung rung) =>
        rung is FetchRung.Browser or FetchRung.ProxyBrowser
            ? browser
            : http;
}
