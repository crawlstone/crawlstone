using Flint.Features.Fetching.Http;
using Microsoft.Playwright;

namespace Flint.Features.Fetching.Browsing;

/// <summary>
/// Waits for the page that another one declares in a `meta http-equiv=refresh`. As over plain HTTP, that is one that
/// comes within seconds, and only the first. Chrome goes there by itself.
/// </summary>
internal sealed class PageRefresh(
    PageActivity activity, PageScripts scripts, ICDPSession session, NetworkClock clock)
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

    /// <summary>Whether the next page was still to come when the time was up.</summary>
    public bool IsCutShort { get; private set; }

    /// <summary>Whether the page has made room for the next one.</summary>
    public async Task<bool> FollowAsync(
        IResponse response, TimeSpan longest, CancellationToken cancellationToken)
    {
        if (!response.Ok || !await IsRefreshingAsync()) return false;

        var start = clock.Now;
        var request = activity.Request;

        while (activity.Response == response && IsAwaited())
        {
            await Task.Delay(Pause, clock.Provider, cancellationToken);
        }

        if (activity.Response == response)
        {
            IsCutShort = clock.Since(start) >= longest;

            // While a page is on its way to the next one, Chrome lets no script read it
            if (IsCutShort) await session.SendAsync("Page.stopLoading");
            return false;
        }

        await scripts.WaitForElementsAsync();
        return true;

        // Once it is asked for, it may take longer, unless it turned out to be a file or nothing
        bool IsAwaited() =>
            clock.Since(start) < longest
            && (activity.Request == request
                ? clock.Since(start) < MetaRefresh.LongestWait
                : activity.IsLoading && !HasStayed());

        bool HasStayed() =>
            Uri.TryCreate(activity.Request?.Url, UriKind.Absolute, out var url) && activity.HasStayedFrom(url);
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
