using System.Collections.Concurrent;
using Microsoft.Playwright;

namespace Flint.Features.Fetching.Browsing;

/// <summary>
/// Stops the scripts of all frames of other sites until it is disposed. Without a script none of them can take the
/// focus or hear a key, also not through a child that runs no script and so has no `FrameGuard`. It works from
/// outside, on their processes: `ChromeLaunch` gives each origin its own, over https and for other domains.
/// </summary>
internal sealed class FramePause : IAsyncDisposable
{
    // A page can ask Chrome for less, and shares its process then with a frame of its domain that asks for it too
    private const string IsApart = "() => self.originAgentCluster !== false";

    // The page can look into what it made itself, whatever address that has
    private const string IsClosed = "element => (element.contentDocument ?? null) === null";

    // Whether each could be stopped
    private readonly ConcurrentDictionary<IFrame, Task<bool>> _stops = new();

    // A frame that goes to another page gets one more, and stands until all of its own have ended
    private readonly ConcurrentBag<ICDPSession> _sessions = [];

    private readonly IPage _page;

    private volatile bool _hasEnded;

    public FramePause(IPage page)
    {
        _page = page;
        page.FrameNavigated += OnNavigated;
    }

    /// <summary>Stops those that run by now; false when one can't be stopped.</summary>
    public async Task<bool> StopAsync()
    {
        var foreign = _page.Frames
            .Where(IsForeign)
            .ToList();

        var stopping = foreign.Select(frame => _stops.GetOrAdd(frame, StopAsync));
        await Task.WhenAll(stopping);
        var others = foreign
            .Where(frame => !Stands(frame))
            .ToList();

        // A page over plain http can be read on the way, frame or not, so only one over https is worth a refusal
        if (others is [] || !_page.Url.StartsWith("https:", StringComparison.OrdinalIgnoreCase)) return true;
        if (await _page.EvaluateAsync<bool>(IsApart)) return true;

        var areClosed = await Task.WhenAll(others.Select(IsClosedAsync));

        return !areClosed.Contains(true);
    }

    public async ValueTask DisposeAsync()
    {
        _hasEnded = true;
        _page.FrameNavigated -= OnNavigated;
        await Task.WhenAll(_sessions.Select(ResumeAsync));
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

    // By itself, or with the frame around it
    private bool Stands(IFrame frame)
    {
        for (var around = frame; around is not null; around = around.ParentFrame)
        {
            if (_stops.TryGetValue(around, out var stop) && stop is { IsCompletedSuccessfully: true, Result: true })
                return true;
        }

        return false;
    }

    private static async Task<bool> IsClosedAsync(IFrame frame)
    {
        try
        {
            await using var element = await frame.FrameElementAsync();
            return await element.EvaluateAsync<bool>(IsClosed);
        }
        catch (PlaywrightException)
        {
            // It is gone
            return false;
        }
    }

    private async Task<bool> StopAsync(IFrame frame)
    {
        try
        {
            var session = await _page.Context.NewCDPSessionAsync(frame);
            _sessions.Add(session);
            await StandAsync(session);

            // Or nobody would let it go on
            if (_hasEnded) await ResumeAsync(session);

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
