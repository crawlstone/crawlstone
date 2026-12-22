using Flint.Features.Fetching.Browsing;
using Flint.Features.Fetching.Http;

namespace Flint.Features.Fetching.Ladder;

/// <summary>What carries out each rung; a proxied one differs by its egress only.</summary>
internal sealed class LadderRungs(HttpRung http, BrowserRung browser, BrowserPool pool)
{
    public bool HasBrowser => pool.IsAvailable;

    public IFetchRung Of(FetchRung rung) =>
        rung is FetchRung.Browser or FetchRung.ProxyBrowser
            ? browser
            : http;
}
