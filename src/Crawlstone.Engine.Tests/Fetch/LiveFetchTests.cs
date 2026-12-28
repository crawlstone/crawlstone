using System.Text;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Fetch;

// The only tests that reach the internet; CRAWLSTONE_LIVE=1 switches them on
[Trait("Category", "Live")]
public class LiveFetchTests(PostgresServer server) : UnitTestBase
{
    private const string Off = "Reaches the internet, set CRAWLSTONE_LIVE=1 to run it";

    public static bool IsLive => Environment.GetEnvironmentVariable("CRAWLSTONE_LIVE") == "1";

    [Theory(Skip = Off, SkipUnless = nameof(IsLive))]
    [InlineData("https://example.com/", "Example Domain")]
    [InlineData("https://www.rfc-editor.org/rfc/rfc9309.html", "Robots Exclusion Protocol")]
    [InlineData("http://example.com/", "Example Domain")]
    public async Task Given_A_Public_Page_It_Is_Fetched(string url, string expected)
    {
        // Arrange
        await using var fixture = await StartAsync();

        // Act
        var outcome = await FetcherOf(fixture).FetchAsync(FetchRequests.Page(new Uri(url)), Ct);

        // Assert
        outcome.Page.StatusCode.Should().Be(200);
        Encoding.UTF8.GetString(outcome.Page.Body).Should().Contain(expected);
        TestContext.Current.SendDiagnosticMessage($"{url}: {outcome.Page.StatusCode}, {outcome.Page.Body.Length} bytes");
    }

    [Fact(Skip = Off, SkipUnless = nameof(IsLive))]
    public async Task Given_A_Public_Page_The_Browser_Takes_Its_Picture()
    {
        // Arrange
        await using var fixture = await StartAsync();
        var needs = FetchNeeds.Plain with
        {
            Screenshot = new ScreenshotSpec(true, null, ImageFormat.Png, null)
        };

        var request = FetchRequests.Page(new Uri("https://example.com/")) with
        {
            Needs = needs
        };

        // Act
        var outcome = await FetcherOf(fixture).FetchAsync(request, Ct);

        // Assert
        outcome.Page.IsRendered.Should().BeTrue();
        outcome.Page.Screenshot.Should().NotBeNull();
        Encoding.UTF8.GetString(outcome.Page.Body).Should().Contain("Example Domain");
    }

    [Theory(Skip = Off, SkipUnless = nameof(IsLive))]
    [InlineData("http://169.254.169.254/")]
    [InlineData("http://localhost:5432/")]
    public async Task Given_An_Address_Inside_The_Network_It_Is_Refused(string url)
    {
        // Arrange
        await using var fixture = await StartAsync();
        var fetch = () => FetcherOf(fixture).FetchAsync(FetchRequests.Page(new Uri(url)), Ct) as Task;

        // Act
        var error = await fetch.Assert.FailsWithAsync(ErrorCode.BlockedAddress);

        // Assert
        error.Message.Should().NotBeEmpty();
        TestContext.Current.SendDiagnosticMessage($"{url}: {error.Code}, {error.Message}");
    }

    // Started here, since a class fixture would start for skipped tests as well
    private async Task<LiveFixture> StartAsync()
    {
        var fixture = new LiveFixture(server);
        await fixture.InitializeAsync();

        return fixture;
    }

    private static IPageFetcher FetcherOf(LiveFixture fixture) =>
        fixture.Host.Services.GetRequiredService<IPageFetcher>();
}
