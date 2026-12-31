using System.Diagnostics;
using System.Diagnostics.Metrics;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Scrape;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Tests.Infrastructure.Security.Secrets.Support;
using Crawlstone.Engine.Tests.Infrastructure.Telemetry.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using OpenTelemetry.Metrics;

namespace Crawlstone.Engine.Tests.Infrastructure.Telemetry;

public class ExportedTelemetryTests(TelemetryFixture fixture) : TestBase(fixture), IClassFixture<TelemetryFixture>
{
    private const string Page = "<title>Prices</title><main><p>All our prices, in one list.</p></main>";

    private const string Secret = "secret-7f3a9c";

    private static Caller Member => new(CallerKind.User, null, "Anna Gruber");

    [Fact]
    public async Task Given_A_Scrape_Its_Steps_Are_Spans_Of_One_Trace()
    {
        // Arrange
        var site = NewSite();
        using var root = new System.Diagnostics.Activity("test") { ActivityTraceFlags = ActivityTraceFlags.Recorded };
        root.Start();

        // Act
        await ScrapeAsync(site.Url("/"));
        root.Stop();

        // Assert
        var names = fixture.Spans.All
            .Where(span => span.TraceId == root.TraceId && span.Source.Name.StartsWith("Crawlstone."))
            .Select(span => span.DisplayName);

        names.Should().Contain(["scrape", "fetch.http", "extract.content"]);
    }

    [Fact]
    public async Task Given_A_Query_That_Nothing_Asked_For_No_Exporter_Takes_It()
    {
        // Arrange
        var database = Host.Services.GetRequiredService<NpgsqlDataSource>();
        await using var query = database.CreateCommand("select 'idle-4c1f'");

        // Act
        await query.ExecuteNonQueryAsync(Ct);

        // Assert
        var spans = fixture.Spans.All.Where(span => SpanText.Of(span).Contains("idle-4c1f")).ToList();
        spans.Should().ContainSingle();
        spans.Should().OnlyContain(span => !span.Recorded);
    }

    [Fact]
    public void Given_A_Planted_Secret_The_Looks_At_The_Spans_And_The_Metrics_Find_It()
    {
        // Arrange
        const string secret = "planted-5b1e0d";
        using var meter = new Meter("Crawlstone.Planted");

        // Act
        var planted = Planted.PlantInSpan(secret);
        meter.CreateCounter<long>(secret).Add(1, new KeyValuePair<string, object?>("word", $"{secret}-tag"));
        Host.Services.GetRequiredService<MeterProvider>().ForceFlush();

        // Assert
        fixture.Spans.Text.Should().ContainAll(planted);
        string.Join('\n', fixture.Metrics.Series).Should().Contain($"Crawlstone.Planted/{secret} word={secret}-tag");
    }

    [Fact]
    public async Task Given_Good_And_Bad_Pages_Neither_A_Span_Nor_A_Metric_Tells_Of_Which_Site()
    {
        // Arrange
        var site = NewSite();
        var missing = $"{Secret}.nowhere.example";

        // Act
        await ScrapeAsync(site.Url($"/{Secret}?token={Secret}"));
        Func<Task> scrapeMissing = () => ScrapeAsync(new Uri($"https://{missing}/{Secret}"));
        await scrapeMissing.Assert.FailsWithAsync(ErrorCode.DnsFailed);
        await RunJobAsync(site.Url($"/{Secret}"));
        Host.Services.GetRequiredService<MeterProvider>().ForceFlush();

        // Assert
        var metrics = string.Join('\n', fixture.Metrics.Series);
        metrics.Should().Contain("Crawlstone.Scrape/crawlstone.scrapes");
        metrics.Should().Contain("System.Net.Http/http.client.request.duration");
        metrics.Should().NotContainAny(site.Name, Secret, "Host=", "Username=");
        fixture.Spans.Text.Should().Contain("Crawlstone.Jobs: job.page");
        fixture.Spans.Text.Should().NotContainAny(site.Name, Secret, "Host=", "Username=");
    }

    private SiteHost NewSite() =>
        Fixture.Site
            .NewHost()
            .Answer("/", SiteAnswers.Html(Page))
            .Answer($"/{Secret}", SiteAnswers.Html(Page));

    private Task ScrapeAsync(Uri url) =>
        Host.Services
            .GetRequiredService<IScraper>()
            .ScrapeAsync(new ScrapeRequest { Url = url }, Member, Ct);

    // Ends once every message of the job is handled
    private Task RunJobAsync(Uri url)
    {
        var starter = Host.Services.GetRequiredService<JobStarter>();
        var request = new BatchRequest { Urls = [url.AbsoluteUri] };

        return TrackActivity().ExecuteAndWaitAsync((Wolverine.IMessageContext _) =>
            starter.StartBatchAsync(request, Member, key: null, Ct));
    }
}
