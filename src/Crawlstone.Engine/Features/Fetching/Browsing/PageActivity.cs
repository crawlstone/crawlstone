using System.Collections.Concurrent;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>What a page loads, and the request and answer of the page itself.</summary>
internal sealed class PageActivity
{
    // A picture that is slow keeps no text away
    private static readonly HashSet<string> Relevant = ["document", "script", "xhr", "fetch"];

    private readonly ConcurrentDictionary<IRequest, byte> _loading = new();

    private readonly IPage _page;

    private readonly TaskCompletionSource _download = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource _breakOff = new(TaskCreationOptions.RunContinuationsAsynchronously);

    // What answered with the page Chrome shows now
    private IResponse? _shown;

    // Those the page didn't follow: they brought nothing, a file, or were broken off
    private readonly ConcurrentDictionary<string, byte> _idle = new();

    private int _started;

    public PageActivity(IPage page)
    {
        _page = page;
        page.Download += (_, _) => OnDownload();
        page.FrameNavigated += (_, frame) => OnNavigated(frame);
        page.Request += (_, request) => OnStarted(request);
        page.Response += (_, response) => OnAnswered(response);
        page.RequestFailed += (_, request) => OnFailed(request);
        page.RequestFinished += (_, request) => OnEnded(request);
    }

    /// <summary>Whether the page is gone, with its Chrome or by itself, so that nothing comes of it any more.</summary>
    public bool IsClosed => _page.IsClosed;

    public int Started => Volatile.Read(ref _started);

    public bool IsLoading => !_loading.IsEmpty;

    /// <summary>Completes when an address the page went to turned out to be a file.</summary>
    public Task Download => _download.Task;

    /// <summary>
    /// Completes when the answer for the page ended before it was complete. Chrome shows what came, and never says that
    /// its elements are there.
    /// </summary>
    public Task BreakOff => _breakOff.Task;

    /// <summary>The last request for the page itself, also one that brought no answer.</summary>
    public IRequest? Request { get; private set; }

    /// <summary>The last answer for the page itself that was no redirect.</summary>
    public IResponse? Response { get; private set; }

    /// <summary>The answer of the page Chrome shows, also while the next one's is there already.</summary>
    public IResponse? Shown => _shown;

    /// <summary>Whether the page has asked for another one since it came, whatever became of that.</summary>
    public bool HasGone => Request != Response?.Request;

    /// <summary>Whether the page stayed where it was when it last went there.</summary>
    public bool HasStayedFrom(Uri address) => _idle.ContainsKey(KeyOf(address));

    private void OnStarted(IRequest request)
    {
        Interlocked.Increment(ref _started);
        if (Relevant.Contains(request.ResourceType)) _loading[request] = 0;
        if (!IsPageItself(request)) return;

        Request = request;
        if (Uri.TryCreate(request.Url, UriKind.Absolute, out var url)) _idle.TryRemove(KeyOf(url), out _);
    }

    private void OnAnswered(IResponse response)
    {
        // Its body never ends
        if (IsEventStream(response)) OnEnded(response.Request);
        if (!IsPageItself(response.Request) || IsRedirect(response)) return;

        if (StaysOnPage(response)) OnStayed(response.Request);
        else Response = response;
    }

    private void OnNavigated(IFrame frame)
    {
        if (frame == _page.MainFrame) _shown = Response;
    }

    // Chrome stays on the page it was on
    private void OnDownload()
    {
        Response = _shown;
        if (Request is { } request) OnStayed(request);
        _download.TrySetResult();
    }

    // One that fails for another reason leaves the page on an address of Chrome's own
    private void OnFailed(IRequest request)
    {
        OnEnded(request);
        if (!IsPageItself(request)) return;

        OnStayed(request);
        if (HasBrokenOff(request.Failure)) _breakOff.TrySetResult();
    }

    /// <summary>Whether the error met the answer for the page and not the way to it.</summary>
    public bool HasBrokenOff(string? error) =>
        !HasGone
        && error is not null
        && NavigationFailures.IsBrokenOff(error);

    private void OnStayed(IRequest request)
    {
        if (Uri.TryCreate(request.Url, UriKind.Absolute, out var url)) _idle[KeyOf(url)] = 0;
    }

    private static string KeyOf(Uri url) => url.GetComponents(UriComponents.HttpRequestUrl, UriFormat.UriEscaped);

    private void OnEnded(IRequest request) => _loading.TryRemove(request, out _);

    private bool IsPageItself(IRequest request) => request.IsNavigationRequest && request.Frame == _page.MainFrame;

    // After an answer without content Chrome shows what it did before
    private bool StaysOnPage(IResponse response) => _shown is not null && response.Status is 204 or 205;

    private static bool IsEventStream(IResponse response) =>
        response.Headers.TryGetValue("content-type", out var type)
        && type.StartsWith("text/event-stream", StringComparison.OrdinalIgnoreCase);

    private static bool IsRedirect(IResponse response) =>
        response.Status is >= 300 and < 400 && response.Headers.ContainsKey("location");
}
