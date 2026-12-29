using System.Text.Json;
using Crawlstone.Engine.Fetch.Bounds;
using Crawlstone.Engine.Fetch.Gateway;
using Crawlstone.Engine.Fetch.Http;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Fetch.Visits;

// Checks every hop of the page and adds caller headers on their site: Playwright's own would repeat them on redirects
internal sealed class RequestHook
{
    // What Chrome does with the page that is there when the next one is refused
    private const string ShowsAnError = "BlockedByClient";

    private const string StaysWhereItIs = "Aborted";

    private readonly ICDPSession _session;

    private readonly string _frame;

    private readonly GatewaySession _gateway;

    private readonly FetchRequest _request;

    private readonly Func<Uri, Task> _admit;

    private readonly IReadOnlyDictionary<string, string> _headers;

    private readonly string _languages;

    private readonly PageWay _way;

    private bool _isAtOnce;

    private RequestHook(
        ICDPSession session, GatewaySession gateway, string frame, VisitPlan plan, PageWay way)
    {
        _way = way;
        _frame = frame;
        _gateway = gateway;
        _session = session;
        _admit = plan.Admit;
        _request = plan.Request;
        _languages = plan.Languages;
        _headers = RequestHeaders.ForBrowser(plan.Request.Headers);
    }

    // Why the last hop was not allowed, or null
    public CrawlstoneException? Failure { get; private set; }

    public static async Task<RequestHook> AttachAsync(
        ICDPSession session, GatewaySession gateway, VisitPlan plan, PageWay way)
    {
        var tree = await session.SendAsync("Page.getFrameTree");
        var frame = tree!.Value
            .GetProperty("frameTree")
            .GetProperty("frame")
            .GetProperty("id")
            .GetString()!;

        var hook = new RequestHook(session, gateway, frame, plan, way);
        session.Event("Fetch.requestPaused").OnEvent += (_, paused) => _ = hook.HandleAsync(paused!.Value);
        session.Event("Page.frameNavigated").OnEvent += (_, arrived) => hook.OnArrived(arrived!.Value);
        session.Event("Page.frameRequestedNavigation").OnEvent += (_, asked) => hook.OnAsked(asked!.Value);
        session.Event("Page.frameScheduledNavigation").OnEvent += (_, planned) => hook.OnScheduled(planned!.Value);

        await session.SendAsync("Page.enable");

        // One rendered ahead is shown without a request, too
        await session.SendAsync("Page.setPrerenderingAllowed", new Dictionary<string, object>
        {
            ["isAllowed"] = false
        });

        await session.SendAsync("Fetch.enable", new Dictionary<string, object>
        {
            ["patterns"] = hook.Patterns()
        });

        return hook;
    }

    private object[] Patterns()
    {
        object documents = new { urlPattern = "*", resourceType = "Document" };
        object answers = new { urlPattern = "*", resourceType = "Document", requestStage = "Response" };
        object[] always = HasActions ? [documents, answers] : [documents];
        if (_headers.Count == 0) return always;

        var host = _request.Url.HostNameType is UriHostNameType.IPv6 ? "*" : _request.Url.IdnHost;

        return [.. always, new { urlPattern = $"*://{host}*" }];
    }

    private async Task HandleAsync(JsonElement paused)
    {
        var id = paused.GetProperty("requestId").GetString()!;

        try
        {
            var target = paused.GetProperty("request");
            if (!Uri.TryCreate(target.GetProperty("url").GetString(), UriKind.Absolute, out var url))
            {
                // Chrome takes `http://a..b/` for an address, and waits for an answer to it
                _way.Refuse(TripOf(paused));
                await RefuseAsync(id, StaysWhereItIs);
                return;
            }

            if (IsAnswer(paused))
            {
                await PassOnAsync(id, url, IsPageItself(paused));
                return;
            }

            if (IsPageItself(paused) && !IsForm(paused) && !_way.MayAskFor(url))
            {
                await RefuseAsync(id, StaysWhereItIs);
                return;
            }

            if (IsPageItself(paused)) await LetGoAsync(TripOf(paused), url);
            else if (IsDocument(paused)) await LetFrameGoAsync(url);

            var headers = HeadersFor(url, target.GetProperty("headers"), IsDocument(paused));
            if (IsFormOfActions(paused)) _gateway.Renew(url);

            await ContinueAsync(id, headers);
        }
        catch (CrawlstoneException failure)
        {
            Failure = failure;
            _way.Refuse(TripOf(paused));
            await RefuseAsync(id, ShowsAnError);
        }
        catch (Exception exception) when (exception is PlaywrightException or OperationCanceledException)
        {
            // The page is gone, or nobody waits for it any more
        }
    }

    private async Task LetGoAsync(string trip, Uri url)
    {
        _way.Begin(trip, url);
        await _admit(url);

        while (!_way.TryLeave(trip, url, out var held))
        {
            await held;
        }
    }

    private async Task LetFrameGoAsync(Uri url)
    {
        while (!_way.MayFrameLoad(url, out var held))
        {
            await held;
        }
    }

    private void OnArrived(JsonElement arrived)
    {
        var frame = arrived.GetProperty("frame");
        if (frame.GetProperty("id").GetString() != _frame) return;

        if (Uri.TryCreate(frame.GetProperty("url").GetString(), UriKind.Absolute, out var url))
            _way.Arrive(frame.GetProperty("loaderId").GetString()!, url);
    }

    // Chrome says how long the page waits only as it begins to; one that asks its site every second may go on
    private void OnScheduled(JsonElement scheduled)
    {
        if (IsRefresh(scheduled)) _isAtOnce = scheduled.GetProperty("delay").GetDouble() < 1;
    }

    // Chrome knows why it leaves, which the request itself doesn't say, and never tells of a place within the page
    private void OnAsked(JsonElement asked)
    {
        if (!IsRefresh(asked)) return;

        _way.Refresh();
        if (_isAtOnce) _way.RefreshAtOnce(asked.GetProperty("url").GetString()!);
    }

    private bool IsRefresh(JsonElement navigation) =>
        navigation.GetProperty("reason").GetString() is "metaTagRefresh" or "httpHeaderRefresh"
        && navigation.GetProperty("frameId").GetString() == _frame;

    // The same for every redirect, and what Chrome names the page by that comes of it
    private static string TripOf(JsonElement paused) => paused.GetProperty("networkId").GetString()!;

    private bool IsPageItself(JsonElement paused) =>
        IsDocument(paused) && paused.GetProperty("frameId").GetString() == _frame;

    private static bool IsDocument(JsonElement paused) =>
        paused.GetProperty("resourceType").GetString() == "Document";

    // A page without actions keeps its tunnels, whose streams would end with them
    private bool IsFormOfActions(JsonElement paused) => HasActions && IsForm(paused);

    private bool HasActions => _request.Needs.Actions.Count > 0;

    private static bool IsAnswer(JsonElement paused) =>
        paused.TryGetProperty("responseStatusCode", out _) || paused.TryGetProperty("responseErrorReason", out _);

    // A frame whose request had left before the page was held doesn't get its page before that is over
    private async Task PassOnAsync(string id, Uri url, bool isPageItself)
    {
        if (!isPageItself) await LetFrameGoAsync(url);

        await _session.SendAsync("Fetch.continueResponse", new Dictionary<string, object>
        {
            ["requestId"] = id
        });
    }

    private static bool IsForm(JsonElement paused) =>
        IsDocument(paused) && paused.GetProperty("request").GetProperty("method").GetString() is not ("GET" or "HEAD");

    // The result replaces what Chrome would send
    private Dictionary<string, string> HeadersFor(Uri url, JsonElement sent, bool isDocument)
    {
        var headers = sent
            .EnumerateObject()
            .ToDictionary(
                header => header.Name, header => header.Value.GetString() ?? "", StringComparer.OrdinalIgnoreCase);

        // Chrome names only the first language when it opens a page
        if (isDocument) headers["Accept-Language"] = _languages;
        if (!Origins.KeepsHeaders(_request.Url, url)) return headers;

        foreach (var (name, value) in _headers)
        {
            headers[name] = value;
        }

        return headers;
    }

    private Task ContinueAsync(string id, Dictionary<string, string> headers) =>
        _session.SendAsync("Fetch.continueRequest", new Dictionary<string, object>
        {
            ["requestId"] = id,
            ["headers"] = headers.Select(header => new { name = header.Key, value = header.Value }).ToArray()
        });

    private async Task RefuseAsync(string id, string reason)
    {
        try
        {
            await _session.SendAsync("Fetch.failRequest", new Dictionary<string, object>
            {
                ["requestId"] = id,
                ["errorReason"] = reason
            });
        }
        catch (PlaywrightException)
        {
            // The page is gone, and the request with it
        }
    }
}
