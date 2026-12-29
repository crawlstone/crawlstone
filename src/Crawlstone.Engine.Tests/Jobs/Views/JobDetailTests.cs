using System.Text.Json;
using Crawlstone.Engine.Content.Results;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Jobs.Options;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Projections;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Jobs.Webhooks;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Tests.Jobs.Support;
using Marten;

namespace Crawlstone.Engine.Tests.Jobs.Views;

public class JobDetailTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    private IJobDetail Detail => Service<IJobDetail>();

    private async Task<Guid> EndedBatchAsync(ScriptedSite site, int pages)
    {
        var id = await StartAsync(Batch(site.Urls(pages)));
        await WaitForEndAsync(id);

        return id;
    }

    [Fact]
    public async Task Given_An_Unknown_Job_There_Is_Nothing_To_Show()
    {
        // Act
        var job = await Detail.ReadAsync(Guid.CreateVersion7(Fixture.Clock.GetUtcNow()), Ct);

        // Assert
        job.Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Job_Of_An_Api_Key_It_Names_The_Key()
    {
        // Arrange
        var key = await IssueKeyAsync($"Reader {Guid.CreateVersion7(Fixture.Clock.GetUtcNow())}");
        var batch = Batch(NewSite().Urls(1));
        var started = await Starter.StartBatchAsync(batch, CallerOf(key), key: null, Ct);
        await WaitForEndAsync(started.Id);

        // Act
        var job = await Detail.ReadAsync(started.Id, Ct);

        // Assert
        job!.KeyId.Should().Be(key.Id);
        job.StartedWithKey.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Batch_That_Ended_Its_Counts_And_Times_Are_Read()
    {
        // Arrange
        var site = NewSite();
        var id = await EndedBatchAsync(site, 3);

        // Act
        var job = await Detail.ReadAsync(id, Ct);

        // Assert
        job!.Status.Should().Be(JobStatus.Completed);
        job.Total.Should().Be(3);
        job.Completed.Should().Be(3);
        job.StartedBy.Should().Be(Job.Member);
        job.FinishedAt.Should().NotBeNull();
        job.ExpiresAt.Should().NotBeNull();
        job.IsExpired.Should().BeFalse();
        job.HasWebhook.Should().BeFalse();
    }

    [Fact]
    public async Task Given_Pages_Read_Without_Their_Actions_The_Job_Warns_Of_Them()
    {
        // Arrange
        var id = await EndedBatchAsync(NewSite(), 2);
        await using (var session = NewSession())
        {
            var stored = await session.LoadAsync<Crawlstone.Engine.Jobs.Projections.Job>(id, Ct);
            session.Store(stored! with { WithoutActions = 1 });
            await session.SaveChangesAsync(Ct);
        }

        // Act
        var job = await Detail.ReadAsync(id, Ct);

        // Assert
        job!.Warnings.Should().ContainSingle();
        job.Warnings[0].Should().StartWith("1 page was read without");
    }

    [Fact]
    public async Task Given_A_Cancelled_Job_It_Names_Who_Cancelled_It()
    {
        // Arrange
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var id = await StartAsync(Batch(site.Urls(2)));
        await held.Arrived.WaitAsync(Ct);

        // Act
        var status = await Detail.CancelAsync(id, Member, Ct);
        var job = await Detail.ReadAsync(id, Ct);

        // Assert
        status.Should().Be(JobStatus.Cancelled);
        job!.CancelledBy.Should().Be(Job.Member);
    }

    [Fact]
    public async Task Given_A_Job_That_Ended_Cancelling_It_Answers_How_It_Ended()
    {
        // Arrange
        var id = await EndedBatchAsync(NewSite(), 1);

        // Act
        var status = await Detail.CancelAsync(id, Member, Ct);

        // Assert
        status.Should().Be(JobStatus.Completed);
    }

    [Fact]
    public async Task Given_Cancel_Of_An_Unknown_Job_It_Answers_Nothing()
    {
        // Act
        var status = await Detail.CancelAsync(Guid.CreateVersion7(Fixture.Clock.GetUtcNow()), Member, Ct);

        // Assert
        status.Should().BeNull();
    }

    [Fact]
    public async Task Given_Pages_They_Come_In_Order_Of_Discovery_A_Part_At_A_Time()
    {
        // Arrange
        var id = await EndedBatchAsync(NewSite(), 5);

        // Act
        var first = await Detail.ListPagesAsync(id, state: null, after: null, 2, Ct);
        var second = await Detail.ListPagesAsync(id, state: null, first.Next, 2, Ct);
        var last = await Detail.ListPagesAsync(id, state: null, second.Next, 2, Ct);

        // Assert
        first.Pages.Select(page => page.Ordinal).Should().Equal(1, 2);
        second.Pages.Select(page => page.Ordinal).Should().Equal(3, 4);
        last.Pages.Select(page => page.Ordinal).Should().Equal(5);
        last.Next.Should().BeNull();
        new[] { first.Total, second.Total }.Should().Equal(5, null);
    }

    [Fact]
    public async Task Given_A_State_Only_Its_Pages_Come()
    {
        // Arrange
        var site = NewSite();
        site.Answer = (request, _) => request.Url.AbsolutePath is "/2"
            ? throw new InvalidOperationException("Broken")
            : Task.FromResult(ScriptedSite.PageOf(request.Url));
        var id = await EndedBatchAsync(site, 3);

        // Act
        var failed = await Detail.ListPagesAsync(id, JobPageState.Failed, after: null, 10, Ct);

        // Assert
        failed.Pages.Select(page => (page.Url.AbsolutePath, page.ErrorCode)).Should().Equal(("/2", "internal"));
        failed.Total.Should().Be(1);
    }

    [Fact]
    public async Task Given_Pages_The_Reader_Lacks_They_Are_Counted_Up_To_A_Limit()
    {
        // Arrange
        var id = await EndedBatchAsync(NewSite(), 6);
        var all = await Detail.ListPagesAsync(id, state: null, after: null, 10, Ct);
        var shown = new ShownPages([all.Pages[0].Id, all.Pages[2].Id], UpTo: 3, ReadEnd: null);

        // Act
        var withinFirst = await Detail.CountUnshownPagesAsync(id, state: null, shown, 100, Ct);
        var pastTheEnd = await Detail.CountUnshownPagesAsync(id, state: null, shown with { ReadEnd = 4 }, 100, Ct);
        var wholeList = await Detail.CountUnshownPagesAsync(id, state: null, shown with { UpTo = null }, 2, Ct);

        // Assert
        withinFirst.Should().Be(1);
        pastTheEnd.Should().Be(3);
        wholeList.Should().Be(2);
    }

    [Fact]
    public async Task Given_Ids_The_Rows_Of_These_Pages_Are_Read_As_They_Are_Now()
    {
        // Arrange
        var id = await EndedBatchAsync(NewSite(), 3);
        var other = await EndedBatchAsync(NewSite(), 1);
        var pages = await PagesOfAsync(id);
        var foreign = await PagesOfAsync(other);

        // Act
        var rows = await Detail.ReadPagesAsync(id, [pages[2].Id, pages[0].Id, foreign[0].Id], Ct);

        // Assert
        rows.Select(row => row.Id).Should().Equal(pages[0].Id, pages[2].Id);
        rows.Should().OnlyContain(row => row.State == JobPageState.Completed && row.Rung == FetchRung.Http);
    }

    [Theory]
    [InlineData(CacheStatus.Hit, true)]
    [InlineData(CacheStatus.Miss, false)]
    public async Task Given_A_Page_Its_Row_Tells_Whether_It_Came_From_The_Cache(CacheStatus cache, bool expected)
    {
        // Arrange
        var site = NewSite();
        var fetch = new FetchInfo(FetchRung.Browser, cache, null, TimeSpan.Zero, []);
        site.Answer = (request, _) => Task.FromResult(ScriptedSite.PageOf(request.Url) with { Fetch = fetch });

        // Act
        var id = await EndedBatchAsync(site, 1);
        var pages = await Detail.ListPagesAsync(id, state: null, after: null, 10, Ct);

        // Assert
        pages.Pages.Should().ContainSingle();
        pages.Pages[0].IsFromCache.Should().Be(expected);
    }

    [Fact]
    public async Task Given_A_Fetched_Page_Its_Content_Comes_As_Text_With_Web_Links_Only()
    {
        // Arrange
        var site = NewSite();
        var longText = new string('a', 100_001);
        site.Answer = (request, _) => Task.FromResult(ScriptedSite.PageOf(request.Url, markdown: longText) with
        {
            Links =
            [
                new("https://example.org/a", "A"),
                new("javascript:alert(1)", "B"),
                new("data:text/html,x", "C")
            ]
        });
        var id = await EndedBatchAsync(site, 1);
        var pages = await PagesOfAsync(id);

        // Act
        var content = await Detail.ReadPageAsync(id, pages[0].Id, Ct);

        // Assert
        content!.Texts.Select(text => (text.Text.Length, text.IsCut)).Should().Equal((100_000, true));
        content.Links.Select(link => link.ToString()).Should().Equal("https://example.org/a");
        content.Title.Should().Be("Preisliste");
        content.IsContentGone.Should().BeFalse();
    }

    [Fact]
    public async Task Given_Links_Without_End_Only_As_Many_As_A_Sheet_Holds_Come_With_Their_True_Count()
    {
        // Arrange
        var site = NewSite();
        var path = new string('a', 1_000);
        site.Answer = (request, _) => Task.FromResult(ScriptedSite.PageOf(request.Url) with
        {
            Links =
            [
                new($"https://example.org/{new string('b', 2_000)}", "Long"),
                .. Enumerable.Range(1, 300).Select(number => new PageLink($"https://example.org/{path}{number}", "A"))
            ]
        });
        var id = await EndedBatchAsync(site, 1);
        var pages = await PagesOfAsync(id);

        // Act
        var content = await Detail.ReadPageAsync(id, pages[0].Id, Ct);

        // Assert
        content!.LinkCount.Should().Be(301);
        content.Links.Sum(link => link.AbsoluteUri.Length).Should().BeInRange(98_000, 100_000);
        content.Links.Should().OnlyContain(link => link.AbsoluteUri.Length <= 2_000);
    }

    [Fact]
    public async Task Given_A_Page_Of_Another_Job_There_Is_No_Content()
    {
        // Arrange
        var id = await EndedBatchAsync(NewSite(), 1);
        var other = await EndedBatchAsync(NewSite(), 1);
        var foreign = await PagesOfAsync(other);

        // Act
        var content = await Detail.ReadPageAsync(id, foreign[0].Id, Ct);

        // Assert
        content.Should().BeNull();
    }

    [Fact]
    public async Task Given_Events_That_Wait_For_A_Secret_All_Say_So_And_Name_No_Next_Try()
    {
        // Arrange
        var jobId = Service<Ids>().New();
        await using var session = Service<IDocumentStore>().LightweightSession();
        session.Store(new WebhookLane { Id = jobId, IsUnsigned = true });
        session.Store(
            Waiting(jobId, number: 1, WebhookClient.NoSecret),
            Waiting(jobId, number: 2, error: null));

        await session.SaveChangesAsync(Ct);

        // Act
        var list = await Detail.ListDeliveriesAsync(jobId, Ct);

        // Assert
        list.Latest
            .Select(row => (row.Answer, row.NextTryAt))
            .Should()
            .Equal(("Needs a signing secret", null), ("Needs a signing secret", null));
    }

    private WebhookDelivery Waiting(Guid jobId, int number, string? error) =>
        new()
        {
            Id = Service<Ids>().New(),
            JobId = jobId,
            Number = number,
            Event = WebhookEvent.Page,
            CreatedAt = DateTimeOffset.UnixEpoch,
            DueAt = DateTimeOffset.UnixEpoch,
            Error = error
        };

    [Fact]
    public async Task Given_Deliveries_They_Say_Nothing_Of_The_Receiver()
    {
        // Arrange
        var receiver = NewReceiver();
        receiver.Answer = context =>
        {
            context.Response.StatusCode = 500;
            return Task.CompletedTask;
        };
        var webhook = new JobWebhook
        {
            Url = new Uri($"{receiver.Url}?token={Job.Secret}"),
            Events = [WebhookEvent.Started]
        };
        var id = await StartAsync(OneByOne(webhook, NewSite().Urls(1)));
        await WaitForDeliveriesAsync(id, deliveries => deliveries is [{ Tries: > 0 }]);

        // Act
        var list = await Detail.ListDeliveriesAsync(id, Ct);

        // Assert
        list.Total.Should().Be(1);
        list.Latest
            .Select(row => (row.Event, row.State, row.Answer, row.NextTryAt is not null))
            .Should()
            .Equal((WebhookEvent.Started, WebhookDeliveryState.Pending, "Answered HTTP 500", true));
        var sent = JsonSerializer.Serialize(list);
        sent.Should().NotContain(receiver.Url.Host);
    }

    [Fact]
    public async Task Given_A_Running_Job_It_Can_Not_Run_Again()
    {
        // Arrange
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var id = await StartAsync(Batch(site.Urls(1)));

        // Act
        var plan = await Detail.PlanRunAgainAsync(id, Ct);

        // Assert
        plan.Problem.Should().Be("This job is still running.");
        await Detail.CancelAsync(id, Member, Ct);
    }

    [Fact]
    public async Task Given_A_Batch_It_Runs_Again_With_Its_Addresses_And_Secret_Headers()
    {
        // Arrange
        var site = NewSite();
        var request = Batch(site.Urls(2));
        var scrape = new Crawlstone.Engine.Scrape.Requests.ScrapeOptions
        {
            Request = new RequestOptions
            {
                Headers = new Dictionary<string, string> { ["Authorization"] = Job.Secret }
            }
        };
        var id = await StartAsync(request with { Scrape = scrape });
        await WaitForEndAsync(id);

        // Act
        var plan = await Detail.PlanRunAgainAsync(id, Ct);
        var again = await Detail.RunAgainAsync(id, Member, Ct);
        await WaitForEndAsync(again.JobId!.Value);

        // Assert
        plan.Addresses.Should().Be(2);
        plan.SendsHeaders.Should().BeTrue();
        plan.ToString().Should().NotContain(Job.Secret);
        again.JobId.Should().NotBe(id);
        site.Visits.Should().HaveCount(4);
        site.Visits.Should().OnlyContain(visit => visit.Request.Headers["Authorization"] == Job.Secret);
        var job = await Detail.ReadAsync(again.JobId.Value, Ct);
        job!.Request.GetRawText().Should().NotContain(Job.Secret);
    }

    [Fact]
    public async Task Given_A_Crawl_It_Runs_Again_From_Its_Start_With_Its_Facade()
    {
        // Arrange
        var site = NewSite();
        var started = await Starter.StartCrawlAsync(
            Crawl(site.Url("/start")), Member, key: null, Ct, JobFacade.Compat);
        await WaitForEndAsync(started.Id);

        // Act
        var plan = await Detail.PlanRunAgainAsync(started.Id, Ct);
        var again = await Detail.RunAgainAsync(started.Id, Member, Ct);
        await WaitForEndAsync(again.JobId!.Value);

        // Assert
        plan.Url.Should().Be(new Uri(site.Url("/start")));
        await using var session = NewSession();
        var job = await session.LoadAsync<Job>(again.JobId!.Value, Ct);
        job!.Facade.Should().Be(JobFacade.Compat);
        job.Url.Should().Be(new Uri(site.Url("/start")));
    }

    [Fact]
    public async Task Given_An_Expired_Batch_It_Says_Why_It_Can_Not_Run_Again()
    {
        // Arrange
        var id = await EndedBatchAsync(NewSite(), 1);
        Fixture.Clock.Advance(TimeSpan.FromHours(new JobsOptions().RetentionHours));

        // Act
        var plan = await Detail.PlanRunAgainAsync(id, Ct);
        var again = await Detail.RunAgainAsync(id, Member, Ct);
        var job = await Detail.ReadAsync(id, Ct);

        // Assert
        plan.Problem.Should().StartWith("The addresses of this batch were deleted");
        again.JobId.Should().BeNull();
        job!.IsExpired.Should().BeTrue();
        job.Completed.Should().Be(1);
    }

    [Fact]
    public async Task Given_An_Expired_Crawl_It_Still_Runs_Again()
    {
        // Arrange
        var site = NewSite();
        var id = await StartAsync(Crawl(site.Url("/start")));
        await WaitForEndAsync(id);
        Fixture.Clock.Advance(TimeSpan.FromHours(new JobsOptions().RetentionHours));

        // Act
        var again = await Detail.RunAgainAsync(id, Member, Ct);

        // Assert
        again.JobId.Should().NotBeNull();
        await WaitForEndAsync(again.JobId!.Value);
    }

    [Fact]
    public async Task Given_A_Request_That_Can_Not_Be_Read_It_Says_So()
    {
        // Arrange
        var id = await EndedBatchAsync(NewSite(), 1);
        await using var session = NewSession();
        var job = await session.LoadAsync<Job>(id, Ct);
        session.Store(job! with { ProtectedRequest = "not a protected text" });
        await session.SaveChangesAsync(Ct);

        // Act
        var plan = await Detail.PlanRunAgainAsync(id, Ct);

        // Assert
        plan.Problem.Should().Be("The request of this job can't be read anymore, so it can't run again.");
    }
}
