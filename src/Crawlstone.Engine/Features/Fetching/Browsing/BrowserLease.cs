using Crawlstone.Engine.Features.Fetching.Gateway;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>
/// A browser context of its own, with nothing of an earlier page and the gateway as its only way out. Disposing
/// closes both and returns at once; the place is free when Chrome has closed the context.
/// </summary>
internal sealed class BrowserLease(
    IBrowserContext context, GatewaySession session, ChromeProcess chrome, Action<BrowserLease> release) : IDisposable
{
    private int _released;

    public IBrowserContext Context => context;

    public GatewaySession Session => session;

    public ChromeProcess Chrome => chrome;

    public bool IsLost => !chrome.Browser.IsConnected;

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _released, 1) != 0) return;

        release(this);
    }
}
