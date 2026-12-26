using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Tests.Fetch.Support;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Tests.Fetch.Browsing.Support;

// For pages that keep Crawlstone waiting for something that never comes
public abstract class LimitedTestBase(BrowserFixture fixture) : BrowserTestBase(fixture)
{
    // Fails where the page is there only once the caller's time is over, which Chrome's first start is no part of
    protected async Task<FetchedPage> LoadInTimeAsync(FetchRequest request)
    {
        var limited = request with
        {
            Timeout = Timeouts.Render
        };

        var started = await Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        started.Dispose();

        return await LoadAsync(limited).WaitAsync(Timeouts.Render, TimeProvider.System, Ct);
    }
}
