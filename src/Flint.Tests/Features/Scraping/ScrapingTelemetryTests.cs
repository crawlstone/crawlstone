using System.Collections.Concurrent;
using System.Diagnostics;
using Flint.Features.Scraping;
using Flint.Tests.Features.Scraping.Support;
using Flint.Tests.Testing.Site;

namespace Flint.Tests.Features.Scraping;

public class ScrapingTelemetryTests(ScrapingFixture fixture) : ScrapingTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Scrape_Its_Span_Has_The_Outcome_But_Neither_The_Host_Nor_The_Path()
    {
        // Arrange
        var site = Fixture.Site.NewHost().Answer($"/{Scraping.Secret}", SiteAnswers.Html(Scraping.Page));
        var spans = new ConcurrentQueue<System.Diagnostics.Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "Flint.Scraping",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = spans.Enqueue
        };

        using var root = new System.Diagnostics.Activity("test");
        root.ActivityTraceFlags = ActivityTraceFlags.Recorded;
        ActivitySource.AddActivityListener(listener);

        // Act
        root.Start();
        await ScrapeAsync(new ScrapeRequest { Url = site.Url($"/{Scraping.Secret}") });

        // Assert
        var span = spans.Single(span => span.TraceId == root.TraceId);
        span.GetTagItem("flint.outcome").Should().Be("ok");
        span.GetTagItem("flint.cache").Should().Be("miss");
        span.TagObjects.Should().NotContain(tag => $"{tag.Value}".Contains(Scraping.Secret));
        span.TagObjects.Should().NotContain(tag => $"{tag.Value}".Contains(site.Name));
    }
}
