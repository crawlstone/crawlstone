using Crawlstone.Engine.Fetch.Verdicts;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Urls;

namespace Crawlstone.Engine.Fetch.Http;

// Follows redirects by hand, so that every hop is checked before it is made
internal sealed class RedirectFollower(EgressNetwork network, HttpExchange exchange)
{
    private const int MostRedirects = 10;

    public async Task<HttpAnswer> FollowAsync(HttpVisit visit, HopEntry enter, CancellationToken cancellationToken)
    {
        string? origin = null;
        var seen = new HashSet<string>();
        visit = visit with
        {
            Url = WithoutUserInfo(visit.Url)
        };

        while (true)
        {
            seen.Add(RequestLine(visit.Url));
            var isNewOrigin = Origins.Of(visit.Url) != origin;
            origin = Origins.Of(visit.Url);

            var answer = await VisitAsync(visit, url => enter(url, isNewOrigin, cancellationToken), cancellationToken);
            if (answer.Location is null) return answer;

            visit = visit.RedirectedTo(GetTarget(answer, seen));
        }
    }

    // Follows a page's own `meta refresh` once, unless it leads back to a page of the chain
    public async Task<HttpAnswer> FollowRefreshAsync(
        HttpVisit visit, HttpAnswer answer, HopEntry enter, CancellationToken cancellationToken)
    {
        if (!answer.IsSuccess || !MediaTypes.IsHtml(answer.ContentType)) return answer;

        var refresh = MetaRefresh.Read(PageText.Decode(answer.Body, answer.DeclaredEncoding));
        if (refresh is null || !TryResolve(answer.Url, refresh, out var target)) return answer;
        if (!IsWeb(target) || RequestLine(target) == RequestLine(answer.Url)) return answer;

        var next = visit.RedirectedTo(answer.Url).RedirectedTo(target);

        return await FollowAsync(next, enter, cancellationToken);
    }

    private async Task<HttpAnswer> VisitAsync(
        HttpVisit visit, Func<Uri, Task<IDisposable?>> enter, CancellationToken cancellationToken)
    {
        await network.EnsureAllowedAsync(visit.Url, visit.Egress, cancellationToken);
        using var place = await enter(visit.Url);

        return await exchange.GetAsync(visit, cancellationToken);
    }

    private static Uri GetTarget(HttpAnswer answer, HashSet<string> seen)
    {
        if (!TryResolve(answer.Url, answer.Location, out var target))
            throw Broken($"The site redirects from {answer.Url.IdnHost} to an address that is no URL");

        if (seen.Contains(RequestLine(target)))
            throw Broken("The site redirects in a circle");

        return seen.Count <= MostRedirects
            ? target
            : throw Broken($"The site redirects more than {MostRedirects} times");
    }

    private static bool TryResolve(Uri current, string? location, out Uri target)
    {
        var isResolved = Uri.TryCreate(current, location, out var resolved) && resolved.HasReadableHost;
        target = isResolved ? WithoutUserInfo(resolved!) : current;

        return isResolved;
    }

    // A page may refresh to an app's own scheme, which a browser without the app ignores
    private static bool IsWeb(Uri url) => url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps;

    // Credentials in a URL would show up in the result, and no request ever carries them
    private static Uri WithoutUserInfo(Uri url)
    {
        if (url.UserInfo.Length == 0) return url;

        var bare = new UriBuilder(url)
        {
            UserName = "",
            Password = ""
        };

        return bare.Uri;
    }

    // A fragment is never sent, so it tells no two requests apart
    private static string RequestLine(Uri url) =>
        url.GetComponents(UriComponents.HttpRequestUrl, UriFormat.UriEscaped);

    private static CrawlstoneException Broken(string message) =>
        new(new CrawlstoneError(ErrorCode.ConnectionFailed, message));
}
