using Flint.Features.Fetching.Http;
using Microsoft.Playwright;

namespace Flint.Features.Fetching.Browsing;

/// <summary>
/// Waits for the page that another one declares in a `meta http-equiv=refresh`. As over plain HTTP, that is one that
/// comes within seconds, and only the first. Chrome goes there by itself, one of 0 s before anybody looks.
/// </summary>
internal sealed class PageRefresh(
    PageActivity activity, PageWay way, PageScripts scripts, PagePatience patience, NetworkClock clock)
{
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(100);

    // What it says and the address it starts from
    private const string Refresh =
        """
        () => {
          const refresh = document.querySelector('meta[http-equiv="refresh" i][content]');
          const said = refresh && [refresh.content, document.baseURI, location.href];
          return said && said.every(part => part.length < 10000) ? said : null;
        }
        """;

    // How many pages had come when a refresh was not waited for any longer
    private int? _arrivals;

    /// <summary>Whether the page that is there now still means to make room for the next one.</summary>
    public bool IsPending => _arrivals == way.Arrivals;

    private bool HasBegun => way.FirstRefresh is not null;

    // It brought the next page, a file or nothing, or was given up
    private bool IsOver => way.FirstRefresh != way.Arrivals || (activity.HasGone && way.Departure is null);

    /// <summary>Whether the page has made room for the next one.</summary>
    public async Task<bool> FollowAsync(IResponse response, CancellationToken cancellationToken)
    {
        if (HasBegun ? IsOver : !response.Ok || !await IsRefreshingAsync()) return false;

        var start = clock.Now;
        var ofCaller = patience.Longest;
        var longest = MetaRefresh.LongestWait < ofCaller ? MetaRefresh.LongestWait : ofCaller;

        while (activity.Response == response && IsAwaited())
        {
            await Task.Delay(Pause, clock.Provider, cancellationToken);
        }

        if (activity.Response == response)
        {
            // Chrome counts the seconds only once all of the page has loaded, its frames too
            if (!HasBegun) _arrivals = way.Arrivals;
            return false;
        }

        await scripts.WaitForElementsAsync();
        return true;

        // Once it is asked for, it may take longer, which `PageRecall` ends
        bool IsAwaited() =>
            !activity.IsClosed
            && (way.Departure is not null || (clock.Since(start) < longest && !(HasBegun && IsOver)));
    }

    private async Task<bool> IsRefreshingAsync()
    {
        var refresh = await scripts.RunAsync<string[]?>(Refresh);
        if (refresh is not [var content, var from, var page] || MetaRefresh.TargetIn(content) is not { } target)
            return false;

        return Uri.TryCreate(from, UriKind.Absolute, out var start)
            && Uri.TryCreate(page, UriKind.Absolute, out var current)
            && Uri.TryCreate(start, target, out var url)
            && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps)
            && Uri.Compare(
                url, current, UriComponents.HttpRequestUrl, UriFormat.UriEscaped, StringComparison.Ordinal) != 0;
    }
}
