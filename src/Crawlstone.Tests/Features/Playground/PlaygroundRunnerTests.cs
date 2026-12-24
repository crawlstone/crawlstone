using System.Collections.Concurrent;
using Crawlstone.Engine.Features.Activity;
using Crawlstone.Engine.Features.Scraping;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Features.Playground;
using Crawlstone.Features.Playground.Runs;
using Crawlstone.Tests.Features.Activity.Support;
using Crawlstone.Tests.Features.Playground.Support;
using Crawlstone.Tests.Features.Scraping.Support;
using Crawlstone.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Features.Playground;

public class PlaygroundRunnerTests(PlaygroundFixture fixture) : TestBase(fixture), IClassFixture<PlaygroundFixture>
{
    private readonly ConcurrentQueue<RunStep> _steps = [];

    private static Caller Member => new(CallerKind.User, null, "Anna Gruber");

    private PlaygroundTestData Playground => Data.Of<PlaygroundTestData>();

    private PlaygroundRunner Runner => Host.Services.GetRequiredService<PlaygroundRunner>();

    [Fact]
    public async Task Given_A_Page_The_Run_Tells_Its_Rung_And_Is_In_The_Log_As_The_Persons()
    {
        // Arrange
        var page = $"<html><body><main><h1>{Playground.Title}</h1><p>{Playground.Text}</p></main></body></html>";
        var site = Fixture.Site.Host(TestSite.Loopback).Answer("/", SiteAnswers.Html(page));

        // Act
        var result = await Runner.ScrapeAsync(RequestOf(site.Url("/")), Member, _steps.Enqueue, Ct);
        var record = await Host.WaitForRecordAsync(result.Id, Ct);

        // Assert
        result.Markdown.Should().Contain(Playground.Text);
        _steps.Should().Equal(RunStep.Http);

        record.Kind.Should().Be(RequestKind.Scrape);
        record.CallerKind.Should().Be(CallerKind.User);
        record.CallerName.Should().Be(Member.Name);
    }

    [Fact]
    public async Task Given_A_Scrape_Of_Somebody_Else_The_Run_Hears_Nothing_Of_It()
    {
        // Arrange
        var visit = new HeldVisit();
        var site = Fixture.Site.Host(TestSite.Loopback).Answer("/held", visit.AnswerAsync);
        site.Answer("/other", SiteAnswers.Html("<p>Anderswo</p>"));
        using var cancelling = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var run = Runner.ScrapeAsync(RequestOf(site.Url("/held")), Member, _steps.Enqueue, cancelling.Token);
        await visit.Arrived.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);

        // Act
        await Host.Services.GetRequiredService<IScraper>().ScrapeAsync(RequestOf(site.Url("/other")), Member, Ct);
        var heard = _steps.ToList();
        await cancelling.CancelAsync();
        await run.ContinueWith(_ => { }, Ct, TaskContinuationOptions.None, TaskScheduler.Default);

        // Assert
        heard.Should().Equal(RunStep.Http);
    }

    [Fact]
    public async Task Given_A_Cancelled_Run_The_Visit_Ends_And_The_Log_Says_Cancelled()
    {
        // Arrange
        var visit = new HeldVisit();
        var site = Fixture.Site.Host("localhost").Answer("/", visit.AnswerAsync);
        using var cancelling = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var run = Runner.ScrapeAsync(RequestOf(site.Url("/")), Member, _steps.Enqueue, cancelling.Token);
        await visit.Arrived.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);

        // Act
        await cancelling.CancelAsync();
        Func<Task> act = () => run;
        await act.Should().ThrowAsync<OperationCanceledException>();
        var record = await Host.WaitForRecordOfHostAsync(site.Url("/").Host, Ct);

        // Assert
        await visit.Left.WaitAsync(Timeouts.Tracked, TimeProvider.System, Ct);
        record.Outcome.Should().Be(RequestOutcome.Cancelled);
    }

    private static ScrapeRequest RequestOf(Uri url) =>
        new()
        {
            Url = url
        };
}
