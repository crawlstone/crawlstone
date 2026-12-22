using System.Collections.Concurrent;
using Microsoft.Playwright;

namespace Flint.Features.Fetching.Browsing;

/// <summary>What a page loads, and the request and answer of the page itself.</summary>
internal sealed class PageActivity
{
    // A picture that is slow keeps no text away
    private static readonly HashSet<string> Relevant = ["document", "script", "xhr", "fetch"];

    private readonly ConcurrentDictionary<IRequest, byte> _loading = new();

    private readonly IPage _page;

    private readonly TaskCompletionSource _download = new(TaskCreationOptions.RunContinuationsAsynchronously);

    // What answered with the page Chrome shows now
    private IResponse? _shown;

    private int _started;

    public PageActivity(IPage page)
    {
        _page = page;
        page.Download += (_, _) => OnDownload();
        page.FrameNavigated += (_, frame) => OnNavigated(frame);
        page.Request += (_, request) => OnStarted(request);
        page.Response += (_, response) => OnAnswered(response);
        page.RequestFailed += (_, request) => OnEnded(request);
        page.RequestFinished += (_, request) => OnEnded(request);
    }

    public int Started => Volatile.Read(ref _started);

    public bool IsLoading => !_loading.IsEmpty;

    /// <summary>Completes when an address the page went to turned out to be a file.</summary>
    public Task Download => _download.Task;

    /// <summary>The last request for the page itself, also one that brought no answer.</summary>
    public IRequest? Request { get; private set; }

    /// <summary>The last answer for the page itself that was no redirect.</summary>
    public IResponse? Response { get; private set; }

    private void OnStarted(IRequest request)
    {
        Interlocked.Increment(ref _started);
        if (Relevant.Contains(request.ResourceType)) _loading[request] = 0;
        if (IsPageItself(request)) Request = request;
    }

    private void OnAnswered(IResponse response)
    {
        // Its body never ends
        if (IsEventStream(response)) OnEnded(response.Request);
        if (IsPageItself(response.Request) && !IsRedirect(response) && !StaysOnPage(response)) Response = response;
    }

    private void OnNavigated(IFrame frame)
    {
        if (frame == _page.MainFrame) _shown = Response;
    }

    // Chrome stays on the page it was on
    private void OnDownload()
    {
        Response = _shown;
        _download.TrySetResult();
    }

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
