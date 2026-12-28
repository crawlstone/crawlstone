using Crawlstone.Engine.Firecrawl.Endpoints;
using Crawlstone.Engine.Jobs.Webhooks;
using Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;
using Crawlstone.Engine.Tests.Jobs.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Secrets;

// The routes of Firecrawl, when all goes well: the address of a page and its headers are secrets there too
public class CompatRouteSecrecyTests(SecrecyFixture fixture) : SecrecyTestBase(fixture)
{
    private const string Page = "<title>Preise</title><main><p>Zirbenholz aus Tirol</p></main>";

    // A picture takes the browser
    [Theory]
    [InlineData("markdown", "fetch.http")]
    [InlineData("screenshot", "fetch.browser")]
    public async Task Given_A_Scrape_That_Succeeds_Neither_Log_Nor_Span_Holds_Its_Secrets(string format, string span)
    {
        // Arrange
        var site = Site.NewHost().Answer("/", SiteAnswers.Html(Page));
        var request = new
        {
            url = site.Url($"/{Secrets.Query}"),
            formats = new[] { format },
            headers = Headers
        };

        // Act
        var (answer, record) = await PostAsync(PostCompatScrapeEndpoint.Route, request, 200);

        // Assert
        Leaks.Should().BeEmpty();
        answer.Should().Contain("\"success\":true");
        TextOf(record).Should().NotContainAny(HiddenInTheRequestLog);
        site.Requests[^1].Header("X-Kunde").Should().Be(Secrets.Header);
        Spans.Should().Contain(line => line.StartsWith(span));
        Spans.Should().Contain(line => line.Contains(PostCompatScrapeEndpoint.Route));
    }

    [Fact]
    public async Task Given_A_Batch_That_Succeeds_Neither_Log_Nor_Span_Nor_Request_Log_Holds_Its_Secrets()
    {
        // Arrange
        var site = Site.NewHost().Answer("/", SiteAnswers.Html(Page));
        var receiver = new WebhookReceiver(Site.NewHost(), $"/{Secrets.Webhook}");
        var request = new
        {
            urls = new[] { site.Url($"/{Secrets.Query}") },
            headers = Headers,
            webhook = new
            {
                url = receiver.Url,
                headers = new { Authorization = Secrets.Webhook }
            }
        };

        // Act
        var (answer, _) = await PostAsync(PostCompatBatchEndpoint.Route, request, 200);
        await Fixture.WaitForDeliveriesAsync(answer, AreOver, Ct);
        var records = string.Join('\n', await RecordsAsync());

        // Assert
        Leaks.Should().BeEmpty();
        records.Should().NotContainAny(HiddenInTheRequestLog);
        site.Requests[^1].Header("X-Kunde").Should().Be(Secrets.Header);
        Fixture.Trace.Lines.Should().Contain(line => line.StartsWith("job.webhook"));
    }

    // A map takes no headers
    [Fact]
    public async Task Given_A_Map_That_Succeeds_Neither_Log_Nor_Span_Holds_Its_Secrets()
    {
        // Arrange
        var site = Site.NewHost();
        site.Robots($"Sitemap: {site.Url($"/map{Secrets.Query}")}");
        site.Answer("/map", SiteAnswers.Text($"{site.Url($"/listed{Secrets.Query}")}"));
        site.Answer("/", SiteAnswers.Html($"<a href='/preise{Secrets.Query}'>Preise</a>"));

        // Act
        var (answer, record) = await PostAsync(
            PostCompatMapEndpoint.Route, new { url = site.Url($"/{Secrets.Query}") }, 200);

        // Assert
        Leaks.Should().BeEmpty();
        answer.Should().ContainAll("/listed", "/preise");
        TextOf(record).Should().NotContainAny(HiddenInTheRequestLog);
        site.Paths.Should().Contain([$"/map{Secrets.Query}", $"/{Secrets.Query}"]);
        Spans.Should().Contain(line => line.Contains(PostCompatMapEndpoint.Route));
    }

    // The start, the page and the end, so nothing of the job can still come to the log
    private static bool AreOver(IReadOnlyList<WebhookDelivery> deliveries) =>
        deliveries.Count(delivery => delivery.State is WebhookDeliveryState.Delivered) == 3;
}
