using System.Text.Json;
using Flint.Features.Fetching.Gateway;
using Flint.Features.Fetching.Http;
using Flint.Infrastructure.Errors;
using Microsoft.Playwright;

namespace Flint.Features.Fetching.Browsing;

/// <summary>
/// Stops requests before Chrome sends them: every hop of the page itself, to check that Flint may go there, and those
/// to the caller's site, to add the caller's headers. Playwright's own way repeats a header on every redirect.
/// </summary>
internal sealed class RequestHook
{
    private readonly ICDPSession _session;

    private readonly string _frame;

    private readonly GatewaySession _gateway;

    private readonly FetchRequest _request;

    private readonly Func<Uri, Task> _admit;

    private readonly IReadOnlyDictionary<string, string> _headers;

    private readonly string _languages;

    private readonly NamedSite _site;

    private readonly Lock _changing = new();

    private Uri _heading;

    // Ends with whatever keeps the page where it is
    private Task _held = Task.CompletedTask;

    private RequestHook(ICDPSession session, GatewaySession gateway, string frame, VisitPlan plan)
    {
        _frame = frame;
        _gateway = gateway;
        _session = session;
        _admit = plan.Admit;
        _request = plan.Request;
        _languages = plan.Languages;
        _heading = plan.Request.Url;
        _site = new NamedSite(plan.Request.Url);
        _headers = RequestHeaders.ForBrowser(plan.Request.Headers);
    }

    /// <summary>Where the page itself went last, known before Chrome sends the request.</summary>
    public Uri Heading
    {
        get
        {
            lock (_changing) return _heading;
        }
    }

    /// <summary>Keeps the page from leaving for another site than the caller's until the result is disposed.</summary>
    public IDisposable Hold()
    {
        var hold = new PageHold();
        lock (_changing) _held = hold.Ended;

        return hold;
    }

    /// <summary>Why the last hop was not allowed, or null.</summary>
    public FlintException? Failure { get; private set; }

    public static async Task<RequestHook> AttachAsync(
        ICDPSession session, GatewaySession gateway, VisitPlan plan)
    {
        var tree = await session.SendAsync("Page.getFrameTree");
        var frame = tree!.Value
            .GetProperty("frameTree")
            .GetProperty("frame")
            .GetProperty("id")
            .GetString()!;

        var hook = new RequestHook(session, gateway, frame, plan);
        session.Event("Fetch.requestPaused").OnEvent += (_, paused) => _ = hook.HandleAsync(paused!.Value);

        await session.SendAsync("Fetch.enable", new Dictionary<string, object>
        {
            ["patterns"] = hook.Patterns()
        });

        return hook;
    }

    private object[] Patterns()
    {
        var documents = new { urlPattern = "*", resourceType = "Document" };
        if (_headers.Count == 0) return [documents];

        var host = _request.Url.HostNameType is UriHostNameType.IPv6 ? "*" : _request.Url.IdnHost;

        return [documents, new { urlPattern = $"*://{host}*" }];
    }

    private async Task HandleAsync(JsonElement paused)
    {
        var id = paused.GetProperty("requestId").GetString()!;

        try
        {
            var target = paused.GetProperty("request");
            if (!Uri.TryCreate(target.GetProperty("url").GetString(), UriKind.Absolute, out var url)) return;
            if (IsPageItself(paused)) await LetGoAsync(url);

            var headers = HeadersFor(url, target.GetProperty("headers"), IsDocument(paused));
            if (IsFormOfActions(paused)) _gateway.Renew(url);

            await ContinueAsync(id, headers);
        }
        catch (FlintException failure)
        {
            Failure = failure;
            await RefuseAsync(id);
        }
        catch (Exception exception) when (exception is PlaywrightException or OperationCanceledException)
        {
            // The page is gone, or nobody waits for it any more
        }
    }

    private async Task LetGoAsync(Uri url)
    {
        await _admit(url);

        while (!HasLetGo(url, out var held))
        {
            await held;
        }
    }

    // One step, so whoever holds the page either sees where it goes or has it wait
    private bool HasLetGo(Uri url, out Task held)
    {
        lock (_changing)
        {
            held = _held;
            if (!held.IsCompleted && !_site.Covers(url)) return false;

            _heading = url;
            return true;
        }
    }

    private bool IsPageItself(JsonElement paused) =>
        IsDocument(paused) && paused.GetProperty("frameId").GetString() == _frame;

    private static bool IsDocument(JsonElement paused) =>
        paused.GetProperty("resourceType").GetString() == "Document";

    // A page without actions keeps its tunnels, whose streams would end with them
    private bool IsFormOfActions(JsonElement paused) =>
        _request.Needs.Actions.Count > 0 && IsForm(paused);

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

    private async Task RefuseAsync(string id)
    {
        try
        {
            await _session.SendAsync("Fetch.failRequest", new Dictionary<string, object>
            {
                ["requestId"] = id,
                ["errorReason"] = "BlockedByClient"
            });
        }
        catch (PlaywrightException)
        {
            // The page is gone, and the request with it
        }
    }
}
