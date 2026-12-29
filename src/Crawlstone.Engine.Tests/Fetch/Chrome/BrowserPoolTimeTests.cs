using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Fetch.Chrome;

// The limits of the pool, on a time that moves only as a test says
public class BrowserPoolTimeTests : BrowserPoolTestBase
{
    // What one request can ask for at most
    private static readonly TimeSpan LongestRequest = TimeSpan.FromMinutes(5);

    private readonly FakeTimeProvider _time = new();

    internal override NetworkClock Clock => field ??= new NetworkClock(_time);

    [Fact]
    public async Task Given_A_Page_That_Takes_As_Long_As_One_May_Its_Replaced_Chrome_Waits_For_It()
    {
        // Arrange
        Browser.CurrentValue.RecycleAfterPages = 1;
        var gate = new TaskCompletionSource();
        var host = Site.NewHost().Answer("/", SiteAnswers.Held(gate.Task, SiteAnswers.Html(Pages.Page)));
        using var old = await LeaseAsync();
        var loading = OpenAsync(old, host.Url("/"));
        (await LeaseAsync()).Dispose();

        // Act
        _time.Advance(LongestRequest);
        (await LeaseAsync()).Dispose();
        gate.SetResult();
        var response = await loading;

        // Assert
        response!.Status.Should().Be(200);
    }
}
