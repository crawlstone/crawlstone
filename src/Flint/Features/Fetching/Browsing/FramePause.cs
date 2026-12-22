using System.Collections.Concurrent;
using Microsoft.Playwright;

namespace Flint.Features.Fetching.Browsing;

/// <summary>
/// Stops the scripts of all frames of other sites until it is disposed. Without a script none of them can take the
/// focus or hear a key, also not through a child that runs no script and so has no `FrameGuard`. It works from
/// outside, on their processes: `ChromeLaunch` gives each origin its own, over https and for other domains.
/// </summary>
internal sealed class FramePause(IPage page) : IAsyncDisposable
{
    private readonly ConcurrentDictionary<IFrame, ICDPSession> _paused = new();

    /// <summary>Stops those that run by now; asked again, those that came since.</summary>
    public async Task StopAsync()
    {
        if (!Uri.TryCreate(page.Url, UriKind.Absolute, out var url)) return;

        var site = new NamedSite(url);
        var foreign = page.Frames
            .Where(frame => frame != page.MainFrame && !site.Covers(frame.Url) && !_paused.ContainsKey(frame))
            .Select(StopAsync);

        await Task.WhenAll(foreign);
    }

    public async ValueTask DisposeAsync() => await Task.WhenAll(_paused.Values.Select(ResumeAsync));

    private async Task StopAsync(IFrame frame)
    {
        try
        {
            var session = await page.Context.NewCDPSessionAsync(frame);
            _paused[frame] = session;
            await session.SendAsync("Debugger.enable");

            // At its next statement, before that does anything
            await session.SendAsync("Debugger.pause");
        }
        catch (PlaywrightException) when (!page.IsClosed)
        {
            // It is gone, or runs in the process of the frame around it and stops with that
        }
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
