using System.Text;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Bounds;
using Crawlstone.Engine.Fetch.Chrome;
using Crawlstone.Engine.Fetch.Gateway;
using Crawlstone.Engine.Fetch.Http;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Infrastructure.Errors;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Fetch.Visits;

// Loads one page in a context of its own and reads what it became
internal sealed class PageVisit
{
    private const int ScrollPauseMs = 100;

    private const int MostFrames = 5;

    private const int LongestFrame = 1024 * 1024;

    // A page that keeps on going to the next one is taken where it is
    private const int MostMoves = 3;

    // The first one, and those at once behind it
    private const int MostRefreshes = 1 + RefreshesAtOnce.Most;

    private const string LedElsewhere = $"The address led to another site, so no action ran. {ActionBounds.Advice}";

    private const string LeftForNothing =
        "The page was on its way to another address, which did not answer in time. This is the page before it.";

    private static readonly string KeepsRefreshing =
        $"The page kept refreshing at once, so Crawlstone stopped it after {RefreshesAtOnce.Most} times.";

    // Chrome shows it in a viewer, unlike Playwright's headless shell, which downloads it
    private const string Pdf = "application/pdf";

    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(100);

    // With less a page that stands still may just wait for data; also the argument of PageReadiness.Script
    private const int EnoughText = 200;

    private readonly TaskCompletionSource _crash = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly IPage _page;

    private readonly PageLimits _limits;

    private readonly NetworkClock _clock;

    private readonly FetchRequest _request;

    private readonly PageWay _way;

    private readonly GatewaySession _gateway;

    private readonly PageActivity _activity;

    private readonly PageScripts _scripts;

    private readonly PageWork _work;

    private readonly PageTime _time;

    private readonly PageRefresh _refresh;

    private readonly PageRecall _recall;

    private readonly LedNavigations _navigations;

    private readonly RequestHook _hook;

    private readonly ICDPSession _session;

    // How many pages had come when the text was read
    private int _read;

    private PageVisit(
        IPage page, ICDPSession session, PageActivity activity, PageWay way, RequestHook hook, GatewaySession gateway,
        VisitPlan plan, NetworkClock clock)
    {
        _way = way;
        _page = page;
        _session = session;
        _hook = hook;
        _clock = clock;
        _limits = plan.Limits;
        _gateway = gateway;
        _activity = activity;
        _request = plan.Request;
        Patience = plan.Patience;
        Patience.Pending = CallerWaits.Of(_request.Needs);
        Patience.PendingActions = CallerWaits.Of(_request.Needs.Actions);
        Patience.IsElsewhere = () => way.IsElsewhere;
        _work = new PageWork(session);
        _scripts = new PageScripts(session, Patience);
        _time = new PageTime(_activity, Patience, _limits.LongestSettle, clock);
        _refresh = new PageRefresh(_activity, way, _scripts, Patience, clock);
        _navigations = new LedNavigations(session, _scripts, way);
        Bounds = new ActionBounds(way);
        _recall = new PageRecall(page, way, Bounds, Patience, session, clock);
        page.Crash += (_, _) => _crash.TrySetResult();
    }

    // Completes when the page takes its tab down; what still runs then may never return
    public Task Crash => _crash.Task;

    // Completes when the page's answer ends before it is complete
    public Task BreakOff => _activity.BreakOff;

    // What to say then; over plain HTTP such an answer is no page either
    public CrawlstoneException BrokenOff() => FailureOf(_activity.Request?.Failure ?? "", null);

    public static async Task<PageVisit> CreateAsync(BrowserLease lease, VisitPlan plan, NetworkClock clock)
    {
        var page = await lease.Context.NewPageAsync();
        var session = await lease.Context.NewCDPSessionAsync(page);
        var activity = new PageActivity(page);
        var way = new PageWay(plan.Request.Url, activity.HasStayedFrom);
        var hook = await RequestHook.AttachAsync(session, lease.Session, plan, way);
        lease.Context.Page += (_, popup) => _ = CloseAsync(popup);

        var visit = new PageVisit(page, session, activity, way, hook, lease.Session, plan, clock);
        if (plan.Request.Needs.Actions.Count > 0) await visit.PrepareForActionsAsync();

        return visit;
    }

    private async Task PrepareForActionsAsync()
    {
        await FrameGuard.AttachAsync(_page);
        await _navigations.AttachAsync();
    }

    private static async Task CloseAsync(IPage popup)
    {
        try
        {
            await popup.CloseAsync();
        }
        catch (PlaywrightException)
        {
            // It is gone already
        }
    }

    public async Task<FetchedPage> LoadAsync(CancellationToken cancellationToken)
    {
        using var reading = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _ = _recall.WatchAsync(reading.Token);

        try
        {
            var page = await ReadAsync(cancellationToken);
            if (_recall.HasCutShort) return page with { IsUnfinished = true };
            if (_recall.HasStopped) return Unfinished(page, LeftForNothing);

            return _way.IsEndless
                ? Unfinished(page, KeepsRefreshing)
                : page;
        }
        finally
        {
            await reading.CancelAsync();
        }
    }

    private static FetchedPage Unfinished(FetchedPage page, string warning) =>
        page with
        {
            IsUnfinished = true,
            Warnings = [.. page.Warnings, warning]
        };

    private async Task<FetchedPage> ReadAsync(CancellationToken cancellationToken)
    {
        await NavigateAsync();
        if (!IsHtml(Arrived())) return await ReadFileAsync(Arrived());

        await _scripts.WaitForElementsAsync();
        await EnsureNoViewerAsync(Arrived());
        var hasSettled = await SettleAtLastAsync(cancellationToken);
        await WaitAsAskedAsync(cancellationToken);
        var isFilled = await FillAsync(hasSettled, cancellationToken);

        // With a text of its own the page is more than the way to a file
        if (_activity.Download.IsCompleted && await ReadTextLengthAsync() < EnoughText) throw await FileAsync();

        // The page's own script may have moved on since
        var response = await ReachedAsync(cancellationToken);
        if (!IsHtml(response)) return await ReadFileAsync(response);
        if (_request.Needs.Actions is [])
        {
            var plain = await ReadPageAsync(cancellationToken);
            return plain with
            {
                IsUnfinished = !isFilled || IsCutShort
            };
        }

        if (!_way.IsAtHome)
        {
            var elsewhere = await ReadWithoutActionsAsync(cancellationToken);
            return elsewhere with
            {
                IsUnfinished = !isFilled || IsCutShort
            };
        }

        var arrivals = _way.Arrivals;
        var hadDownload = HasStartedDownload;
        var runner = new ActionRunner(
            this, _way, _navigations, _page, _scripts, _session, _clock, _limits, _request.Progress);
        var performed = await runner.RunAsync(_request.Needs.Actions, cancellationToken);
        var page = await ReadReachedAsync(hadDownload, cancellationToken);
        var wasUnfilled = !isFilled && arrivals == _way.Arrivals;

        return page with
        {
            IsUnfinished = IsCutShort || await IsUnwrittenAsync(wasUnfilled),
            Actions = performed.Results,
            Warnings = [.. page.Warnings, .. performed.Warnings]
        };
    }

    // Each page the one before it makes room for has the time of any page
    private async Task<bool> SettleAtLastAsync(CancellationToken cancellationToken)
    {
        var hasSettled = await SettleAsync(cancellationToken);

        for (var refreshes = 0; refreshes < MostRefreshes; refreshes++)
        {
            if (!await _refresh.FollowAsync(Arrived(), cancellationToken)) break;
            hasSettled = await SettleAsync(cancellationToken);
        }

        return hasSettled;
    }

    // What they type was meant for the site the caller named
    private async Task<FetchedPage> ReadWithoutActionsAsync(CancellationToken cancellationToken)
    {
        // None of them comes any more, not even when the page goes home as it is read
        Patience.PendingActions = CallerWaits.None;
        var page = await ReadPageAsync(cancellationToken);
        var results = new ActionResults
        {
            Outcomes = ActionRunner.Skipped(_request.Needs.Actions, 0, LedElsewhere)
        };

        return page with
        {
            Actions = results,
            Warnings = [.. page.Warnings, LedElsewhere]
        };
    }

    // The actions may have led to another page, or to a file, which only a second request could bring
    private async Task<FetchedPage> ReadReachedAsync(bool hadDownload, CancellationToken cancellationToken)
    {
        try
        {
            var page = await ReadPageAsync(cancellationToken);

            return HasStartedDownload && !hadDownload
                ? throw FileAfterActions(null)
                : page;
        }
        catch (DownloadStartedException exception)
        {
            throw FileAfterActions(exception);
        }
    }

    private static CrawlstoneException FileAfterActions(Exception? cause) =>
        new(
            new CrawlstoneError(
                ErrorCode.Unprocessable, "The actions led to a file, which Crawlstone does not download."),
            cause);

    private async Task<FetchedPage> ReadPageAsync(CancellationToken cancellationToken)
    {
        var (response, html) = await ReadTogetherAsync(cancellationToken);
        if (html is null) return await ReadFileAsync(response);

        // Before the picture, which takes a while: the page may leave its address meanwhile
        var page = await CreatePageAsync(response, html, Encoding.UTF8, isRendered: true);
        var (screenshot, warnings) = _request.Needs.Screenshot is { } spec
            ? await ShootAsync(spec, cancellationToken)
            : (null, []);

        return page with
        {
            Screenshot = screenshot,
            ScreenshotProblem = _request.Needs.Screenshot is not null && screenshot is null ? warnings[0] : null,
            Warnings = warnings
        };
    }

    // The page may leave in between, and a text belongs to the status and the headers it came with; null for a file
    private async Task<(IResponse Response, byte[]? Html)> ReadTogetherAsync(CancellationToken cancellationToken)
    {
        for (var moves = 0; ; moves++)
        {
            _read = _way.Arrivals;
            var response = await ReachedAsync(cancellationToken);
            if (!IsHtml(response)) return (response, null);

            await EnsureNoViewerAsync(response);
            await _refresh.LookAsync(response);
            var html = await ReadHtmlAsync();
            if (!HasGoneOn || moves == MostMoves) return (response, html);
        }
    }

    // Whether the page has started a download, which the browser refuses
    public bool HasStartedDownload => _activity.Download.IsCompleted;

    public ActionBounds Bounds { get; }

    public PagePatience Patience { get; }

    // Fails when the page stands on an address Crawlstone refused or never reached
    public void EnsureArrived() => Arrived();

    // The address the page stands on, as a caller can use it
    public Uri CurrentUrl => FinalUrl(Arrived());

    // Of the page that is there now, whatever became of those before it
    private bool IsCutShort => _refresh.IsPending || !_scripts.HadElements || HasGoneOn;

    // Then its status or its picture may be another page's
    private bool HasGoneOn => _way.Arrivals != _read;

    // Not the one that is just leaving, unless the next one doesn't come
    private async Task<IResponse> ReachedAsync(CancellationToken cancellationToken)
    {
        while (_way.Departure is not null && !_activity.IsClosed && Patience.Longest > TimeSpan.Zero)
        {
            await Task.Delay(Pause, _clock.Provider, cancellationToken);
        }

        await _recall.Rest.WaitAsync(cancellationToken);

        return Arrived();
    }

    private async Task NavigateAsync()
    {
        var options = new PageGotoOptions
        {
            // The caller's deadline closes the page
            Timeout = 0,
            WaitUntil = WaitUntilState.Commit
        };

        try
        {
            await _page.GotoAsync(_request.Url.AbsoluteUri, options);
        }
        catch (PlaywrightException exception) when (exception.Message.Contains("Download is starting"))
        {
            throw await FileAsync();
        }
        catch (PlaywrightException exception) when (exception.Message.Contains("interrupted by another navigation"))
        {
            // The page is there, and its script went on already
        }
        catch (PlaywrightException exception) when (IsBodiless(exception))
        {
            // A 204 leaves Chrome where it was
        }
        catch (PlaywrightException exception) when (exception.Message.Contains("net::"))
        {
            throw FailureOf(exception.Message, exception);
        }
    }

    private bool IsBodiless(PlaywrightException exception) =>
        NavigationFailures.IsAborted(exception.Message) && _activity.Response is { Status: 204 or 205 };

    private async Task<Exception> FileAsync()
    {
        var url = PageAddress();
        var cookies = await CallerCookies.ReadAsync(_page.Context, url);

        return new DownloadStartedException(url, cookies);
    }

    private Uri PageAddress() =>
        Uri.TryCreate(_activity.Request?.Url, UriKind.Absolute, out var url)
            ? url
            : _request.Url;

    // What the page stands on, or the failure that stopped it
    private IResponse Arrived()
    {
        if (_page.Url.StartsWith("chrome-error:", StringComparison.Ordinal))
            throw FailureOf(_activity.Request?.Failure ?? "", null);

        var answer = _recall.HasStopped ? _activity.Shown : _activity.Response;
        if (answer is not { } response) throw FailureOf("", null);
        if (IsOfGateway(response)) throw FailureOf("ERR_TUNNEL_CONNECTION_FAILED", null);

        return response;
    }

    // Inside a tunnel the gateway answers nothing, so there the mark is the site's own
    private static bool IsOfGateway(IResponse response) =>
        response.Url.StartsWith("http:", StringComparison.OrdinalIgnoreCase)
        && response.Headers.ContainsKey(GatewayConnection.Mark.ToLowerInvariant());

    private CrawlstoneException FailureOf(string message, Exception? cause)
    {
        if (_hook.Failure is { } refused) return refused;
        if (_gateway.HasUsedUp) return BodyReader.TooLarge(new BodyLimit(GatewaySession.MostBytes));

        var url = PageAddress();
        if (_activity.HasBrokenOff(message)) return NavigationFailures.BrokenOff(message, url);

        var known = NavigationFailures.IsOfGateway(message, url) ? _gateway.FailureAt(url) : null;

        return known ?? NavigationFailures.Translate(message, url, cause);
    }

    // Without a type Chrome looked at the content itself
    private static bool IsHtml(IResponse response) =>
        response.Status is not (204 or 205)
        && (!response.Headers.TryGetValue("content-type", out var type)
            || string.IsNullOrWhiteSpace(type)
            || MediaTypes.IsHtml(type));

    // Waits until the page rests, false when it never did in the time it has
    public async Task<bool> SettleAsync(CancellationToken cancellationToken)
    {
        var length = -1;
        _time.Begin();

        while (_time.Left > TimeSpan.Zero)
        {
            var started = _activity.Started;
            await _work.ReadAsync();
            await Task.Delay(_limits.Quiet, _clock.Provider, cancellationToken);
            if (_activity.Started == started && !_activity.IsLoading) return true;

            var before = length;
            length = await ReadTextLengthAsync();
            if (_time.TryRestart()) continue;
            if (length == before && length >= EnoughText) return true;
        }

        return false;
    }

    // Rests like `SettleAsync`, but not before the page an action has begun to load is there, however slow it is
    public async Task ArriveAsync(CancellationToken cancellationToken)
    {
        await SettleAsync(cancellationToken);
        if (!_way.IsLeaving) return;

        while (_way.IsLeaving && !_activity.IsClosed)
        {
            await Task.Delay(_limits.Quiet, _clock.Provider, cancellationToken);
        }

        await SettleAsync(cancellationToken);
    }

    // A script that waits for a timer or a socket asks the network nothing; false when it never wrote
    private async Task<bool> FillAsync(bool hasSettled, CancellationToken cancellationToken)
    {
        if (!CanFill()) return true;

        var seen = await ReadReadinessAsync();
        _time.TryRestart();
        var isAtWork = seen.IsThin && await _work.ReadAsync();
        if (!seen.IsWaiting && !isAtWork) return true;

        var isQuiet = hasSettled;

        while (_time.Left is var left && left > TimeSpan.Zero)
        {
            var started = _activity.Started;
            await Task.Delay(left < _limits.Quiet ? left : _limits.Quiet, _clock.Provider, cancellationToken);
            if (!CanFill()) return true;

            var before = seen;
            seen = await ReadReadinessAsync();
            _time.TryRestart();
            isQuiet = _activity.Started == started && !_activity.IsLoading;
            isAtWork = seen.IsThin && await _work.ReadAsync();
            if (isQuiet && !isAtWork && !seen.IsWaiting && seen.Text == before.Text) return true;
        }

        // A mere sentence is the page only once nothing goes on behind it
        return !seen.IsUnwritten && (!seen.MayBeUnwritten || (isQuiet && !isAtWork));
    }

    // Behind the actions, which may have done something about a page that was still at work before
    private async Task<bool> IsUnwrittenAsync(bool wasUnfilled)
    {
        try
        {
            if (!CanFill()) return false;

            var readiness = await ReadReadinessAsync();
            return readiness.IsUnwritten || (wasUnfilled && readiness.MayBeUnwritten);
        }
        catch (Exception exception) when (exception is PlaywrightException or CrawlstoneException)
        {
            // The page is read already, and its actions can't run again
            return false;
        }
    }

    // A caller's selector says better what to wait for, and a refusal or a file has nothing more to come
    private bool CanFill() =>
        _request.Needs.WaitSelector is null
        && !HasStartedDownload
        && Arrived() is { Ok: true } response
        && IsHtml(response);

    private async Task<PageReadiness> ReadReadinessAsync()
    {
        var readiness = await _scripts.RunAsync<PageReadiness>(PageReadiness.Script, EnoughText);

        return readiness!;
    }

    private Task<int> ReadTextLengthAsync() => _scripts.RunAsync<int>(PageSnapshot.TextLength);

    private async Task WaitAsAskedAsync(CancellationToken cancellationToken)
    {
        if (_request.Needs.WaitSelector is { } selector) await WaitForAsync(selector);
        Patience.Pending = CallerWaits.None;
        if (_request.Needs.Wait > TimeSpan.Zero)
            await Task.Delay(_request.Needs.Wait, _clock.Provider, cancellationToken);
    }

    private async Task WaitForAsync(string selector)
    {
        var options = new PageWaitForSelectorOptions
        {
            Timeout = 0
        };

        try
        {
            await _page.WaitForSelectorAsync($"css={selector}", options);
        }
        catch (PlaywrightException exception) when (IsBadSelector(exception))
        {
            throw new CrawlstoneException(
                new CrawlstoneError(ErrorCode.InvalidRequest, $"The selector {selector} is not valid CSS"), exception);
        }
    }

    private static bool IsBadSelector(PlaywrightException exception) =>
        exception.Message.Contains("selector", StringComparison.OrdinalIgnoreCase)
        && !exception.Message.Contains("closed", StringComparison.OrdinalIgnoreCase);

    public async Task<byte[]> ReadHtmlAsync()
    {
        var frames = _request.Needs.IncludeFrames ? MostFrames : 0;
        var html = await _scripts.RunAsync<string>(PageSnapshot.Html, _limits.Bytes, frames, LongestFrame);

        return html is null
            ? throw TooLarge()
            : EnsureFits(Encoding.UTF8.GetBytes(html));
    }

    private async Task<FetchedPage> ReadFileAsync(IResponse response)
    {
        response.Headers.TryGetValue("content-type", out var type);
        if (!_request.TakesFiles) MediaTypes.EnsureReadable(type);
        if (MediaTypes.Of(type) is Pdf) throw await FileAsync();

        var body = await ReadBodyAsync(response);

        return await CreatePageAsync(response, EnsureFits(body), MediaTypes.EncodingOf(type), isRendered: false);
    }

    // Without a type Chrome opens a PDF by its content, and the document of its viewer is empty
    private async Task EnsureNoViewerAsync(IResponse response)
    {
        if (response.Headers.TryGetValue("content-type", out var type) && MediaTypes.Of(type) is not null) return;
        if (await _scripts.RunAsync<string>(PageSnapshot.ContentType) is Pdf) throw await FileAsync();
    }

    private async Task<byte[]> ReadBodyAsync(IResponse response)
    {
        if (response.Status is 204 or 205) return [];

        try
        {
            // Of a file it keeps, Chrome never hands out the content
            var reading = response.BodyAsync();
            if (await Task.WhenAny(reading, _activity.Download) == reading) return await reading;
        }
        catch (PlaywrightException) when (!_page.IsClosed)
        {
            // Nor of one that was too long for it
        }

        throw await FileAsync();
    }

    // Without a picture the one warning says why
    public async Task<(CapturedImage? Screenshot, IReadOnlyList<string> Warnings)> ShootAsync(
        ScreenshotSpec spec, CancellationToken cancellationToken)
    {
        if (spec.Selector is { } selector) return await ShootElementAsync(spec, selector, cancellationToken);
        if (spec.Clip is { } clip)
        {
            await ScrollThroughAsync(spec, cancellationToken);
            return await TakePartAsync(spec, clip);
        }

        if (!spec.FullPage) return (await TakeAsync(spec), []);

        await ScrollThroughAsync(spec, cancellationToken);
        var window = _page.ViewportSize!;
        var hidden = await _scripts.RunAsync<long>(PageScroller.HiddenHeight);
        if (hidden == 0) return await TakeWholeAsync(spec, 0);

        // The page stands still and a box in it scrolls, which shows all it has in a window high enough
        var height = window.Height + hidden;
        await _page.SetViewportSizeAsync(window.Width, (int)Math.Min(height, HighestOf(spec)));
        await SettleAsync(cancellationToken);
        var shot = await TakeWholeAsync(spec, height);
        await _page.SetViewportSizeAsync(window.Width, window.Height);

        return shot;
    }

    private async Task<(CapturedImage? Screenshot, IReadOnlyList<string> Warnings)> ShootElementAsync(
        ScreenshotSpec spec, string selector, CancellationToken cancellationToken)
    {
        if (await _scripts.RunAsync<double[]>(ShotArea.Element, selector, true) is not null)
            await SettleAsync(cancellationToken);

        await PageFonts.WaitAsync(_scripts);
        var box = await _scripts.RunAsync<double[]>(ShotArea.Element, selector, false);

        return box is [var x, var y, var wide, var high]
            ? await TakePartAsync(spec, new ImageClip(x, y, wide, high))
            : (null, [$"There is no screenshot: no visible element matches `{selector}`."]);
    }

    private async Task<(CapturedImage? Screenshot, IReadOnlyList<string> Warnings)> TakePartAsync(
        ScreenshotSpec spec, ImageClip part)
    {
        var page = await _scripts.RunAsync<double[]>(ShotArea.PageSize) ?? [0, 0, 0, 0];
        if (ShotArea.Within(part, page) is not { } there)
            return (null, [$"There is no screenshot: the page ends at {page[2]} x {page[3]} pixels."]);

        var fitting = ShotArea.Fitting(there, spec.Format);
        var image = await TakeAsync(spec with { Clip = fitting });

        return fitting == there
            ? (image, [])
            : (image, [$"The screenshot shows the first {fitting.Width:0} x {fitting.Height:0} pixels of that part."]);
    }

    private async Task<(CapturedImage? Screenshot, IReadOnlyList<string> Warnings)> TakeWholeAsync(
        ScreenshotSpec spec, long leastHeight)
    {
        var image = await TakeAsync(spec);

        // Read behind the picture, since a page can grow until then
        var height = Math.Max(leastHeight, await _scripts.RunAsync<long>(PageSnapshot.Height));

        var highest = HighestOf(spec);

        return height > highest
            ? (image, [$"The screenshot shows the first {highest} of the page's {height} pixels."])
            : (image, []);
    }

    private async Task<CapturedImage> TakeAsync(ScreenshotSpec spec)
    {
        await PageFonts.WaitAsync(_scripts);
        var content = await _page.ScreenshotAsync(OptionsFor(spec));

        return new CapturedImage(EnsureFits(content), spec.Format);
    }

    private async Task ScrollThroughAsync(ScreenshotSpec spec, CancellationToken cancellationToken)
    {
        var end = spec.Clip is { } clip ? clip.Y + clip.Height : HighestOf(spec);
        await _scripts.RunAsync<object>(PageScroller.ScrollThrough, end, ScrollPauseMs);
        await SettleAsync(cancellationToken);
    }

    private PageScreenshotOptions OptionsFor(ScreenshotSpec spec)
    {
        // Only of a full page does Playwright measure a part from the page's corner
        var isOfPage = spec.FullPage || spec.Clip is not null;

        return new PageScreenshotOptions
        {
            Timeout = 0,
            FullPage = isOfPage,
            Scale = ScreenshotScale.Css,
            Quality = spec.Format is ImageFormat.Png ? null : spec.Quality,
            Clip = isOfPage ? ClipOf(spec.Clip ?? TopOfPage(spec)) : null,
            Animations = ScreenshotAnimations.Disabled,
            Type = spec.Format switch
            {
                ImageFormat.Jpeg => ScreenshotType.Jpeg,
                ImageFormat.Webp => ScreenshotType.Webp,
                _ => ScreenshotType.Png
            }
        };
    }

    // The most a picture may show, whatever the page has become since; Playwright cuts it down to a smaller page
    private ImageClip TopOfPage(ScreenshotSpec spec) =>
        new(X: 0, Y: 0, Width: _page.ViewportSize!.Width, Height: HighestOf(spec));

    private int HighestOf(ScreenshotSpec spec) => ShotArea.HighestOf(spec.Format, _page.ViewportSize!.Width);

    private static Clip ClipOf(ImageClip clip) =>
        new()
        {
            X = (float)clip.X,
            Y = (float)clip.Y,
            Width = (float)clip.Width,
            Height = (float)clip.Height
        };

    private async Task<FetchedPage> CreatePageAsync(
        IResponse response, byte[] body, Encoding? encoding, bool isRendered)
    {
        var headers = await response.AllHeadersAsync();

        return new FetchedPage(
            RequestedUrl: _request.Url,
            FinalUrl: FinalUrl(response),
            StatusCode: response.Status,
            ContentType: headers.GetValueOrDefault("content-type"),
            Headers: new Dictionary<string, string>(headers, StringComparer.OrdinalIgnoreCase),
            Body: body,
            DeclaredEncoding: encoding,
            IsRendered: isRendered,
            Screenshot: null,
            Actions: null
        );
    }

    // An app changes the address without a request, but `blob:` and `about:` are none a caller can use
    private Uri FinalUrl(IResponse response)
    {
        var isWeb = Uri.TryCreate(_page.Url, UriKind.Absolute, out var url)
            && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps);

        return isWeb && response.Status is not (204 or 205)
            ? url!
            : new Uri(response.Url);
    }

    private byte[] EnsureFits(byte[] content) =>
        content.Length <= _limits.Bytes
            ? content
            : throw TooLarge();

    private CrawlstoneException TooLarge() => BodyReader.TooLarge(new BodyLimit(_limits.Bytes));
}
