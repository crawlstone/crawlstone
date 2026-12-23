using Flint.Features.Fetching.Http;
using Microsoft.Playwright;

namespace Flint.Features.Fetching.Browsing;

/// <summary>
/// Waits for the page that another one declares in a `meta http-equiv=refresh`. As over plain HTTP, that is one that
/// comes within seconds, and only the first; behind it those at once count too. Chrome goes there by itself, one of 0 s
/// before anybody looks.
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

    // How many pages had come when one was not waited for any longer, though it was to make room for the next
    private int? _pending;

    private bool _hasFollowed;

    /// <summary>Whether the page that is there now still means to make room for the next one.</summary>
    public bool IsPending => _pending == way.Arrivals;

    private bool HasBegun => way.FirstRefresh == way.Arrivals || way.HasRefreshedAtOnce;

    // It brought a file or nothing, or was given up
    private bool IsOver => way.IsEndless || (activity.HasGone && way.Departure is null);

    // Those behind the first one count only when nobody could read the page between them
    private bool IsFirst => !_hasFollowed && way.FirstRefresh is null;

    /// <summary>Whether the page has made room for the next one.</summary>
    public async Task<bool> FollowAsync(IResponse response, CancellationToken cancellationToken)
    {
        var arrivals = way.Arrivals;
        var isLeaving = HasBegun
            ? !IsOver
            : await IsRefreshingAsync(response);

        // Another page may have come as this one was looked at
        if (!isLeaving) return arrivals != way.Arrivals;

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
            if (!HasBegun) _pending = arrivals;
            return false;
        }

        _hasFollowed = true;
        await scripts.WaitForElementsAsync();
        return true;

        // Once it is asked for, it may take longer, which `PageRecall` ends
        bool IsAwaited() =>
            !activity.IsClosed
            && (way.Departure is not null || (clock.Since(start) < longest && !IsDone()));

        bool IsDone() => arrivals != way.Arrivals || (HasBegun && IsOver);
    }

    /// <summary>Notes whether the page that is about to be read has yet to make room at once.</summary>
    public async Task LookAsync(IResponse response)
    {
        var arrivals = way.Arrivals;
        var isLeaving = HasBegun
            ? !IsOver
            : await ReadAsync(response) is var (content, start, page)
                && MetaRefresh.LeavesAtOnce(content, start, page);

        if (isLeaving) _pending = arrivals;
    }

    private async Task<bool> IsRefreshingAsync(IResponse response)
    {
        if (await ReadAsync(response) is not var (content, start, page)) return false;

        return MetaRefresh.LeavesAtOnce(content, start, page)
            || (IsFirst && MetaRefresh.LeadsOn(content, start, page));
    }

    // What the page declares, the address it starts from and the page's own
    private async Task<(string Content, Uri Start, Uri Page)?> ReadAsync(IResponse response)
    {
        if (!response.Ok) return null;

        // Of the header and the element Chrome takes the one that comes first
        var url = new Uri(response.Url);
        var isByHeader = response.Headers.TryGetValue("refresh", out var header)
            && MetaRefresh.LeavesAtOnce(header, url, url);

        if (isByHeader) return (header!, url, url);
        if (await scripts.RunAsync<string[]?>(Refresh) is not [var content, var from, var current]) return null;

        return Uri.TryCreate(from, UriKind.Absolute, out var start)
            && Uri.TryCreate(current, UriKind.Absolute, out var page)
            ? (content, start, page)
            : null;
    }
}
