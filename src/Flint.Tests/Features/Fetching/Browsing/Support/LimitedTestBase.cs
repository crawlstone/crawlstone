using Flint.Features.Fetching;
using Flint.Tests.Features.Fetching.Support;

namespace Flint.Tests.Features.Fetching.Browsing.Support;

// For pages that keep Flint waiting for something that never comes
public abstract class LimitedTestBase(BrowserFixture fixture) : BrowserTestBase(fixture)
{
    // Fails where the page is there only once the caller's time is over
    protected Task<FetchedPage> LoadInTimeAsync(FetchRequest request)
    {
        var limited = request with
        {
            Timeout = Timeouts.Render
        };

        return LoadAsync(limited).WaitAsync(Timeouts.Render, TimeProvider.System, Ct);
    }
}
