using Crawlstone.Engine.Features.Fetching.Gateway;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

// Its own context with the gateway as only way out; disposing returns at once, the place frees when Chrome closed it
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
