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
    private readonly ConcurrentDictionary<IFrame, ICDPSession> _paused = new();

    private readonly IPage _page;

    private volatile bool _hasEnded;

    public FramePause(IPage page)
    {
        _page = page;
        page.FrameNavigated += OnNavigated;
    }

    /// <summary>
    /// Stops those that run by now, asked again those that came since; false when one can't be stopped.
    /// </summary>
    public async Task<bool> StopAsync()
    {
        if (!Uri.TryCreate(_page.Url, UriKind.Absolute, out var url)) return true;

        var site = new NamedSite(url);
        var foreign = _page.Frames
            .Where(frame => IsForeign(site, frame) && !_paused.ContainsKey(frame))
            .ToList();

        await Task.WhenAll(foreign.Select(StopAsync));

        return !foreign.Any(RunsBesidePage);
    }

    // A page over plain http can be read on the way, frame or not, so only one over https is worth a refusal
    private bool RunsBesidePage(IFrame frame)
    {
        if (frame.IsDetached || !frame.Url.StartsWith("https:", StringComparison.OrdinalIgnoreCase)) return false;

        for (var around = frame; around is not null; around = around.ParentFrame)
        {
            if (_paused.ContainsKey(around)) return false;
        }

        return true;
    }

    public async ValueTask DisposeAsync()
    {
        _hasEnded = true;
        _page.FrameNavigated -= OnNavigated;
        await Task.WhenAll(_paused.Values.Select(ResumeAsync));
    }

    // A page that was on its way already comes in a process of its own, where nothing has stopped it
    private void OnNavigated(object? sender, IFrame frame)
    {
        _paused.TryRemove(frame, out _);
        if (Uri.TryCreate(_page.Url, UriKind.Absolute, out var url) && IsForeign(new NamedSite(url), frame))
            _ = StopAsync(frame).ContinueWith(done => done.Exception, TaskScheduler.Default);
    }

    private bool IsForeign(NamedSite site, IFrame frame) => frame != _page.MainFrame && !site.Covers(frame.Url);

    private async Task StopAsync(IFrame frame)
    {
        try
        {
            var session = await _page.Context.NewCDPSessionAsync(frame);
            _paused[frame] = session;
            await StandAsync(session);

            // Or nobody would let it go on
            if (_hasEnded) await ResumeAsync(session);
        }
        catch (PlaywrightException) when (!_page.IsClosed)
        {
            // It is gone, or runs in the process of the frame around it and stops with that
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
