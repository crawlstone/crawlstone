using System.Collections.Concurrent;
using Flint.Features.Playground;
using Flint.Features.Playground.Runs;
using Flint.Features.Scraping;
using Flint.Infrastructure.Callers;
using Flint.Tests.Features.Playground.Support;
using Flint.Tests.Features.Scraping.Support;
using Flint.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Features.Playground;

public class RunWithModelTests(ModelFixture fixture) : TestBase(fixture), IClassFixture<ModelFixture>
{
    private PlaygroundTestData Playground => Data.Of<PlaygroundTestData>();

    [Fact]
    public async Task Given_A_Summary_The_Run_Tells_When_The_Model_Has_The_Page()
    {
        // Arrange
        var steps = new ConcurrentQueue<RunStep>();
        var page = $"<html><body><main><h1>{Playground.Title}</h1><p>{Playground.Text}</p></main></body></html>";
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Html(page));
        fixture.ModelFor(Playground.Text).Says("Kurz gesagt.");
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
