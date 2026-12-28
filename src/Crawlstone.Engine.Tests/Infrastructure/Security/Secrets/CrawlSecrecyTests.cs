using Crawlstone.Engine.Jobs.Endpoints;
using Crawlstone.Engine.Jobs.Webhooks;
using Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;
using Crawlstone.Engine.Tests.Jobs.Support;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Secrets;

// A job runs without its caller, so whatever goes wrong ends up in a log rather than in an answer
public class CrawlSecrecyTests(SecrecyFixture fixture) : SecrecyTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Crawl_Behind_A_Login_Neither_Log_Nor_Span_Nor_Request_Log_Holds_Its_Secrets()
    {
        // Arrange
        var site = Site.NewHost();
        var receiver = new WebhookReceiver(Site.NewHost(), $"/{Secrets.Webhook}");
        site.Robots($"Sitemap: {site.Url($"/map{Secrets.Query}")}");
        site.Answer("/map", SiteAnswers.Text($"{site.Url($"/listed{Secrets.Query}")}"));
        site.Answer("/listed", SiteAnswers.Html("<p>Zirbenholz aus Tirol"));
        site.Answer("/broken", SiteAnswers.Reset());
        site.Answer("/", SiteAnswers.Html($"<a href='/broken{Secrets.Query}'>Preise</a>"));

        // Act
        var (answer, _) = await PostAsync(PostCrawlEndpoint.Route, CrawlOf(site, receiver.Url), 202);
        var webhooks = await receiver.WaitForAsync(5, Ct);
        await Fixture.WaitForDeliveriesAsync(answer, AreOver, Ct);
        var records = await RecordsAsync();

        // Assert
        Leaks.Should().BeEmpty();
        records.Should().NotContainMatch($"*{Secrets.Token}*");
        records.Should().NotContainMatch($"*{Secrets.Header}*");
        records.Should().NotContainMatch($"*{Secrets.Cookie}*");
        records.Should().NotContainMatch($"*{Secrets.Webhook}*");
        webhooks[0].Headers["Authorization"].Should().Be(Secrets.Webhook);
        site.Paths.Should().Contain([$"/map{Secrets.Query}", $"/listed{Secrets.Query}", $"/broken{Secrets.Query}"]);
    }

    [Theory]
    [InlineData("reset")]
    [InlineData("nowhere")]
    public async Task Given_A_Webhook_That_Cannot_Be_Delivered_Neither_Log_Nor_Span_Holds_Its_Address(string way)
    {
        // Arrange
        var site = Site.NewHost().Answer("/", SiteAnswers.Html("<p>Zirbenholz aus Tirol"));
        var host = Site.NewHost().Answer($"/{Secrets.Webhook}", SiteAnswers.Reset());
        var target = way is "reset"
            ? host.Url($"/{Secrets.Webhook}")
            : new Uri($"http://nowhere.example/{Secrets.Webhook}");

        // Act
        var (answer, _) = await PostAsync(PostCrawlEndpoint.Route, CrawlOf(site, target), 202);
        var deliveries = await Fixture.WaitForDeliveriesAsync(answer, all => all.Any(sent => sent.Tries > 0), Ct);

        // Assert
        Leaks.Should().BeEmpty();
        deliveries[0].Attempts[0].StatusCode.Should().BeNull();
        deliveries[0].Attempts[0].Error.Should().NotContain(Secrets.Webhook);
        Fixture.Trace.Lines.Should().Contain(line => line.StartsWith("job.webhook"));
    }

    // The start, three pages and the end, so nothing of the job can still come to the log
    private static bool AreOver(IReadOnlyList<WebhookDelivery> deliveries) =>
        deliveries.Count(delivery => delivery.State is WebhookDeliveryState.Delivered) == 5;

    private object CrawlOf(SiteHost site, Uri receiver) =>
        new
        {
            url = site.Url($"/{Secrets.Query}"),
            scrape = new
            {
                request = new { headers = Headers }
            },
            webhook = new
            {
                url = $"{receiver}?key={Secrets.Webhook}",
                headers = new { Authorization = Secrets.Webhook }
            }
        };
}
