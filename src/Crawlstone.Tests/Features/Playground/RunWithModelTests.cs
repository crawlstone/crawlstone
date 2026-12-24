using System.Collections.Concurrent;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Features.Playground;
using Crawlstone.Features.Playground.Runs;
using Crawlstone.Tests.Features.Playground.Support;
using Crawlstone.Tests.Features.Extraction.Support;
using Crawlstone.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Features.Playground;

public class RunWithModelTests(PlaygroundModelFixture fixture) : TestBase(fixture), IClassFixture<PlaygroundModelFixture>
{
    private PlaygroundTestData Playground => Data.Of<PlaygroundTestData>();

    [Fact]
    public async Task Given_A_Summary_The_Run_Tells_When_The_Model_Has_The_Page()
    {
        // Arrange
        var steps = new ConcurrentQueue<RunStep>();
        var page = $"<html><body><main><h1>{Playground.Title}</h1><p>{Playground.Text}</p></main></body></html>";
        var site = Fixture.Site.Host(TestSite.Loopback).Answer("/", SiteAnswers.Html(page));
        site.Answer(ModelSite.ChatPath, ModelSite.AnswerTo(Playground.Text, "Kurz gesagt."));
        var request = new ScrapeRequest
        {
            Url = site.Url("/"),
            Formats = [new SummaryFormat()]
        };

        // Act
        var result = await Host.Services
            .GetRequiredService<PlaygroundRunner>()
            .ScrapeAsync(request, new Caller(CallerKind.User, null, "Anna Gruber"), steps.Enqueue, Ct);

        // Assert
        steps.Should().Equal(RunStep.Http, RunStep.Model);
        result.Summary.Should().Be("Kurz gesagt.");
    }
}
