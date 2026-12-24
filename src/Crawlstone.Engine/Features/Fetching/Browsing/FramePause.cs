using System.Collections.Concurrent;
using Crawlstone.Engine.Features.Fetching.Http;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>
/// Stops the scripts of all frames of other sites until it is disposed. Without a script none of them can take the
/// focus or hear a key, also not through a child that runs no script and so has no `FrameGuard`. It works from
/// outside, on their processes, of which `ChromeLaunch` gives each origin its own.
/// </summary>
internal sealed class FramePause : IAsyncDisposable
{
    // A frame that is just going to another page can't be stopped at that moment
    private const int Attempts = 3;

    // Chrome answers nothing for a frame that is on its way to a slow page
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(1);

    // Whether each could be stopped
    private readonly ConcurrentDictionary<IFrame, Task<bool>> _stops = new();

    // A frame that goes to another page gets one more, and stands until all of its own have ended
    private readonly ConcurrentBag<ICDPSession> _sessions = [];

    private readonly IPage _page;

    private readonly NetworkClock _clock;

    private volatile bool _hasEnded;

    public FramePause(IPage page, NetworkClock clock)
    {
        _page = page;
        _clock = clock;
        page.FrameNavigated += OnNavigated;
    }

    /// <summary>Stops those that run by now; false when one can't be stopped.</summary>
    public async Task<bool> StopAsync()
    {
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            await WaitAsync(Running().Select(StopOnceAsync));
            if (!Running().Any(MayListen)) return true;
        }

        return false;
    }

    // One without a site that surely can't be stopped alone is the page's own
    private bool MayListen(IFrame frame) =>
        OriginOf(frame) is not null || _stops.TryGetValue(frame, out var stop) && !stop.IsCompleted;

    private List<IFrame> Running() =>
    [
        .. _page.Frames.Where(frame => IsForeign(frame) && !Stands(frame))
    ];

    // A frame without one is empty or made by another page, whose process it shares and with which it stops
    private static string? OriginOf(IFrame frame)
    {
        const string blob = "blob:";
        var address = frame.Url.StartsWith(blob, StringComparison.OrdinalIgnoreCase)
            ? frame.Url[blob.Length..]
            : frame.Url;

        return Uri.TryCreate(address, UriKind.Absolute, out var url) && url.Scheme is ("http" or "https")
            ? Origins.Of(url)
            : null;
    }

    private Task<bool> StopOnceAsync(IFrame frame) =>
        _stops.AddOrUpdate(frame, StopAsync, (_, last) => last.IsCompleted ? StopAsync(frame) : last);

    public async ValueTask DisposeAsync()
    {
        _hasEnded = true;
        _page.FrameNavigated -= OnNavigated;
        await WaitAsync(_sessions.Select(ResumeAsync));
    }

    // What takes longer goes on by itself
    private async Task WaitAsync(IEnumerable<Task> work)
    {
        var all = Task.WhenAll(work);
        await Task.WhenAny(all, Task.Delay(Patience, _clock.Provider));
    }

    // A page that was on its way already comes in a process of its own, where nothing has stopped it
    private void OnNavigated(object? sender, IFrame frame)
    {
        if (IsForeign(frame)) _stops[frame] = StopAsync(frame);
    }

    private bool IsForeign(IFrame frame) =>
        frame != _page.MainFrame
        && Uri.TryCreate(_page.Url, UriKind.Absolute, out var url)
        && !new NamedSite(url).Covers(frame.Url);

    // By itself, or with one around it in whose process it is
    private bool Stands(IFrame frame)
    {
        var origin = OriginOf(frame);

        for (var around = frame; around is not null; around = around.ParentFrame)
        {
            var isShared = around == frame || origin is null || origin == OriginOf(around);
            if (isShared && IsStopped(around)) return true;
        }

        return false;
    }

    private bool IsStopped(IFrame frame) =>
        _stops.TryGetValue(frame, out var stop) && stop is { IsCompletedSuccessfully: true, Result: true };

    private async Task<bool> StopAsync(IFrame frame)
    {
        try
        {
            var session = await _page.Context.NewCDPSessionAsync(frame);
            await StandAsync(session);
            _sessions.Add(session);

            // Or nobody would let it go on
            if (_hasEnded) await ResumeAsync(session);

            return true;
        }
        catch (PlaywrightException exception) when (exception.Message.Contains("Script execution is prohibited"))
        {
            // Its sandbox allows none, which is as good as stopped
            return true;
        }
        catch (PlaywrightException)
        {
            // It is gone, or runs in the process of the frame around it and stops with that
            return false;
        }
    }

    // At a statement only, and a timer can move the focus without one: it gets one, answered at once if it stands
    private static async Task StandAsync(ICDPSession session)
    {
        var stands = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        session.Event("Debugger.paused").OnEvent += (_, _) => stands.TrySetResult();
        await session.SendAsync("Debugger.enable");
        await session.SendAsync("Debugger.pause");

        var statement = session.SendAsync("Runtime.evaluate", new Dictionary<string, object>
        {
            ["expression"] = "0"
        });

        _ = statement.ContinueWith(done => done.Exception, TaskScheduler.Default);
        await Task.WhenAny(stands.Task, statement);
    }

    private async Task ResumeAsync(ICDPSession session)
    {
        try
        {
            await session.SendAsync("Debugger.disable");
            await session.DetachAsync();
        }
        catch (PlaywrightException)
        {
            // The frame is gone
        }
    }
}
