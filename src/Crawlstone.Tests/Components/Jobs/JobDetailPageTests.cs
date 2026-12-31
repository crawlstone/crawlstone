using Bunit.TestDoubles;
using Crawlstone.Components.Jobs;
using Crawlstone.Dashboard.Components.Jobs;
using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Jobs.Views;
using Crawlstone.Engine.Jobs.Webhooks;
using Crawlstone.Security.SignIn;
using Crawlstone.Tests.Components.Jobs.Support;
using Crawlstone.Ui.Forms.Filters;
using Crawlstone.Ui.Forms.Selects;
using Crawlstone.Ui.Foundations.Buttons;
using Crawlstone.Ui.Overlays.Dialogs;
using Crawlstone.Ui.Overlays.Toasts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Crawlstone.Tests.Components.Jobs;

public class JobDetailPageTests : ComponentTestBase
{
    private readonly StubJobDetail _jobs = new();

    private readonly LiveFeed _feed = new(NullLogger<LiveFeed>.Instance);

    private readonly TimerRecorder _clock = new(JobDetailsFake.Start + TimeSpan.FromMinutes(5));

    private readonly BunitAuthorizationContext _auth;

    public JobDetailPageTests()
    {
        Services.AddSingleton<IJobDetail>(_jobs);
        Services.AddSingleton<ILiveFeed>(_feed);
        Services.AddSingleton<TimeProvider>(_clock);
        Services.AddSingleton<ToastService>();
        _auth = AddAuthorization();
        _auth.SetAuthorized("Anna Gruber").SetPolicies(SignInPolicies.Dashboard);
    }

    private static JobDetails Running =>
        JobDetailsFake.Running(JobKind.Crawl) with { Total = 128, Completed = 74, Failed = 3 };

    private static JobDetails Ended =>
        JobDetailsFake.Ended(JobStatus.Completed) with { Total = 128, Completed = 125, Failed = 3 };

    private static JobPageRow FailedRow =>
        new(
            new Guid("0194e000-0000-7000-8000-000000000011"), 2, new Uri("https://docs.example/guides/b"),
            JobPageState.Failed, null, null, 900, "timeout", "The page took too long.");

    private IRenderedComponent<JobDetailPage> Show(JobDetails job)
    {
        _jobs.Jobs[job.Id] = job;
        return Show(job.Id.ToString());
    }

    private IRenderedComponent<JobDetailPage> Show(string id)
    {
        var cut = Render<CascadingAuthenticationState>(parameters => parameters
            .AddChildContent<JobDetailPage>(page => page.Add(x => x.Id, id)));

        return cut.FindComponent<JobDetailPage>();
    }

    private async Task PublishAsync(IRenderedComponent<JobDetailPage> cut, Guid jobId)
    {
        _feed.Publish(new LiveUpdate(LiveTopics.Job(jobId), jobId));
        await cut.InvokeAsync(() => _clock.Advance(TimeSpan.FromMilliseconds(500)));
    }

    // A retry's timer is set once its read has failed, at a moment the test can't see: time passes a step at a time
    private bool PassTimeUntil(Func<bool> isThere, TimeSpan atMost) =>
        SpinWait.SpinUntil(
            () =>
            {
                if (isThere()) return true;

                _clock.Advance(TimeSpan.FromSeconds(1));
                return false;
            },
            atMost);

    private static string Text(IRenderedComponent<JobDetailPage> cut, string selector) =>
        string.Join(' ', cut.Find(selector).TextContent.Split(default(char[]), StringSplitOptions.RemoveEmptyEntries));

    // As a click that was on its way when the dialog closed
    private static EventCallback<MouseEventArgs> PressOf(IRenderedComponent<JobDetailPage> cut, ButtonVariant variant) =>
        cut
            .FindComponents<Dialog>()
            .Single(dialog => dialog.Instance.Open)
            .FindComponents<Button>()
            .Single(button => button.Instance.Variant == variant)
            .Instance
            .OnClick;

    private static AngleSharp.Dom.IElement ButtonNamed(IRenderedComponent<JobDetailPage> cut, string text) =>
        cut.FindAll("button").Single(button => button.TextContent.Trim() == text);

    [Fact]
    public void Given_A_Read_Under_Way_It_Shows_It_Is_Loading()
    {
        // Arrange
        _jobs.Held = new TaskCompletionSource().Task;

        // Act
        var cut = Show(Running);

        // Assert
        cut.Find(".job-loading").GetAttribute("role").Should().Be("status");
    }

    [Theory]
    [InlineData("not-an-id")]
    [InlineData("0194e000-0000-7000-8000-0000000000ff")]
    public void Given_An_Id_Of_No_Job_It_Says_So(string id)
    {
        // Act
        var cut = Show(id);

        // Assert
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("There is no such job."), Timeouts.Render);
    }

    [Fact]
    public async Task Given_A_Read_That_Fails_Retrying_Shows_The_Job()
    {
        // Arrange
        _jobs.Failure = new InvalidOperationException("down");
        var cut = Show(Running);
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("The job couldn't be read."), Timeouts.Render);
        _jobs.Failure = null;

        // Act
        await ButtonNamed(cut, "Try again").ClickAsync();

        // Assert
        cut.WaitForAssertion(
            () => Text(cut, "h1").Should().Be("Crawl of docs.example/guides"), Timeouts.Render);
    }

    [Fact]
    public void Given_No_Permission_Nothing_Of_The_Job_Is_Read()
    {
        // Arrange
        _auth.SetPolicies();

        // Act
        var cut = Show(Running);

        // Assert
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("You don't have access to jobs."), Timeouts.Render);
        _jobs.Read.Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Running_Crawl_Its_Head_And_Progress_Are_Said()
    {
        // Arrange
        var job = Running with
        {
            Request = System.Text.Json.JsonSerializer.SerializeToElement(new { limit = 500, maxDepth = 3 })
        };

        // Act
        var cut = Show(job);

        // Assert
        cut.WaitForAssertion(() => Text(cut, ".job-started").Should().Be("Running Started by Anna Gruber 5 min ago Crawl"));
        Text(cut, ".job-asked").Should().Be("Up to 500 pages, 3 links deep.");
        Text(cut, ".job-progress-words").Should().Contain("77 of 128 pages found so far done, 3 of them failed.");
        cut.Find("[role=progressbar]").GetAttribute("aria-valuenow").Should().Be("77");
        cut.Find(".job-request .code-block").TextContent.Should().Contain("\"maxDepth\": 3");
    }

    [Fact]
    public void Given_A_Job_Its_Id_Stands_Nowhere_On_The_Page()
    {
        // Arrange
        var job = Ended;

        // Act
        var cut = Show(job);

        // Assert
        cut.WaitForElement("h1", Timeouts.Render);
        cut.Markup.Should().NotContain(job.Id.ToString());
    }

    [Fact]
    public async Task Given_An_Update_The_Progress_Changes_And_The_Change_Of_Status_Is_Announced()
    {
        // Arrange
        var job = Running;
        var cut = Show(job);
        cut.WaitForElement(".job-progress-words", Timeouts.Render);
        _jobs.Jobs[job.Id] = Ended;

        // Act
        await PublishAsync(cut, job.Id);

        // Assert
        cut.WaitForAssertion(
            () => Text(cut, "[aria-live=polite]").Should().StartWith("Completed in 3 min 12 s."), Timeouts.Render);
        ButtonNamed(cut, "Run again").Should().NotBeNull();
        cut.Markup.Should().Contain("Results are deleted");
    }

    [Fact]
    public async Task Given_An_Older_Read_That_Finishes_Last_The_Newer_One_Stays()
    {
        // Arrange
        var job = Running;
        var older = new TaskCompletionSource<JobDetails?>();
        _jobs.NextReads.Enqueue(older.Task);
        var cut = Show(job);
        _jobs.Jobs[job.Id] = Ended;
        await PublishAsync(cut, job.Id);
        cut.WaitForElement(".job-progress-words", Timeouts.Render);

        // Act
        await cut.InvokeAsync(() => older.SetResult(job));

        // Assert
        Text(cut, ".job-started").Should().StartWith("Completed");
    }

    [Fact]
    public async Task Given_Older_Deliveries_That_Come_Last_The_Newer_Ones_Stay()
    {
        // Arrange
        var job = Running with { HasWebhook = true };
        var older = new TaskCompletionSource<DeliveryList>();
        _jobs.NextDeliveries.Enqueue(older.Task);
        var cut = Show(job);
        _jobs.Deliveries = new DeliveryList([], 7, 0);
        await PublishAsync(cut, job.Id);
        cut.WaitForElement(".job-deliveries", Timeouts.Render);

        // Act
        await cut.InvokeAsync(() => older.SetResult(new DeliveryList([], 1, 0)));

        // Assert
        Text(cut, ".job-deliveries p").Should().Be("The latest 0 of 7 events.");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_The_Last_Update_Whose_Read_Fails_It_Is_Asked_Again(bool isOutOfTime)
    {
        // Arrange
        var job = Running;
        var cut = Show(job);
        cut.WaitForElement(".job-progress-words", Timeouts.Render);
        _jobs.Jobs[job.Id] = Ended;
        _jobs.NextReads.Enqueue(Task.FromException<JobDetails?>(
            isOutOfTime ? new OperationCanceledException() : new InvalidOperationException("down")));
        await PublishAsync(cut, job.Id);

        // Act
        PassTimeUntil(() => Text(cut, ".job-started").StartsWith("Completed"), Timeouts.Render);

        // Assert
        Text(cut, ".job-started").Should().StartWith("Completed");
    }

    [Fact]
    public async Task Given_Deliveries_That_Fail_After_The_Last_Update_They_Are_Asked_Again()
    {
        // Arrange
        var job = Running with { HasWebhook = true };
        var cut = Show(job);
        cut.WaitForElement(".job-deliveries", Timeouts.Render);
        _jobs.Deliveries = new DeliveryList([], 7, 0);
        _jobs.NextDeliveries.Enqueue(Task.FromException<DeliveryList>(new InvalidOperationException("down")));
        await PublishAsync(cut, job.Id);

        // Act
        PassTimeUntil(() => Text(cut, ".job-deliveries p").EndsWith("7 events."), Timeouts.Render);

        // Assert
        Text(cut, ".job-deliveries p").Should().Be("The latest 0 of 7 events.");
    }

    [Fact]
    public async Task Given_Reads_That_Keep_Failing_It_Stops_Asking()
    {
        // Arrange
        var job = Running;
        var cut = Show(job);
        cut.WaitForElement(".job-progress-words", Timeouts.Render);
        var reads = _jobs.Read.Count;
        _jobs.Failure = new InvalidOperationException("down");
        await PublishAsync(cut, job.Id);

        // Act
        var hasRetried = PassTimeUntil(() => _jobs.Read.Count == reads + 21, Timeouts.Render);
        var asksOn = PassTimeUntil(() => _jobs.Read.Count > reads + 21, Timeouts.ShortFetch);

        // Assert
        hasRetried.Should().BeTrue();
        asksOn.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Job_That_Is_Gone_While_Shown_It_Says_So()
    {
        // Arrange
        var job = Running;
        var cut = Show(job);
        cut.WaitForElement(".job-progress-words", Timeouts.Render);
        _jobs.Jobs.Clear();

        // Act
        await PublishAsync(cut, job.Id);

        // Assert
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("This job no longer exists."), Timeouts.Render);
    }

    [Fact]
    public void Given_An_Expired_Job_The_Pages_Are_Said_To_Be_Deleted_And_The_Counts_Stay()
    {
        // Act
        var cut = Show(Ended with { IsExpired = true, HasWebhook = true });

        // Assert
        cut.WaitForAssertion(
            () => Text(cut, ".job-expired").Should().StartWith("The pages of this job were deleted"), Timeouts.Render);
        cut.FindAll(".job-pages").Should().BeEmpty();
        cut.FindAll(".job-deliveries").Should().BeEmpty();
        Text(cut, ".job-progress-words").Should().Contain("128 of 128 pages done, 3 of them failed.");
    }

    [Fact]
    public void Given_A_Running_Job_Without_Pages_It_Says_So()
    {
        // Act
        var cut = Show(JobDetailsFake.Running(JobKind.Batch));

        // Assert
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("No pages yet."), Timeouts.Render);
    }

    [Fact]
    public void Given_A_State_Without_A_Page_It_Offers_All_Pages()
    {
        // Arrange
        Services.GetRequiredService<NavigationManager>().NavigateTo("/jobs/x?state=failed");

        // Act
        var cut = Show(Running);

        // Assert
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("No page has failed."), Timeouts.Render);
        ButtonNamed(cut, "Show all pages").Should().NotBeNull();
        _jobs.Listed.Should().Equal(JobPageState.Failed);
    }

    [Fact]
    public void Given_A_Failed_Page_Its_Row_Says_Why_In_Words()
    {
        // Arrange
        _jobs.Pages.Add(FailedRow);

        // Act
        var cut = Show(Running);

        // Assert
        cut.WaitForElement(".job-page-open", Timeouts.Render);
        cut.Markup.Should().Contain("Timed out. The page took too long.");
        cut.Markup.Should().NotContain(">timeout<");
    }

    [Fact]
    public void Given_A_Page_Of_The_Jobs_Own_Site_It_Is_Named_By_Its_Path()
    {
        // Arrange
        _jobs.Pages.Add(FailedRow);

        // Act
        var cut = Show(Running);

        // Assert
        cut.WaitForElement(".job-page-open", Timeouts.Render);
        Text(cut, ".job-page-open").Should().Be("/guides/b");
    }

    [Theory]
    [InlineData(30, "Shortly")]
    [InlineData(3600, "in 1 h")]
    public void Given_A_Try_To_Come_It_Says_When(int seconds, string words)
    {
        // Arrange
        var next = JobDetailsFake.Start + TimeSpan.FromMinutes(5) + TimeSpan.FromSeconds(seconds);
        _jobs.Deliveries = new DeliveryList(
            [new DeliveryRow(1, WebhookEvent.Started, null, WebhookDeliveryState.Pending, 1, "Not sent", next)], 1, 0);

        // Act
        var cut = Show(Running with { HasWebhook = true });

        // Assert
        cut.WaitForElement(".job-deliveries .data-table-body tr", Timeouts.Render);
        cut.Find(".job-deliveries .data-table-body").TextContent.Should().Contain(words);
    }

    [Fact]
    public async Task Given_New_Pages_Under_A_State_They_Are_Offered_And_The_Rows_Stay()
    {
        // Arrange
        _jobs.Pages.Add(FailedRow);
        var job = Running;
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo($"/jobs/{job.Id}?state=failed");
        var cut = Show(job);
        cut.WaitForElement(".job-page-open", Timeouts.Render);
        var listed = _jobs.Listed.Count;
        _jobs.Newer = 3;

        // Act
        await PublishAsync(cut, job.Id);

        // Assert
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Show 3 new pages"), Timeouts.Render);
        _jobs.Listed.Should().HaveCount(listed);
    }

    [Fact]
    public async Task Given_An_Opened_Page_Its_Content_Is_Shown_As_Text()
    {
        // Arrange
        _jobs.Pages.Add(FailedRow);
        _jobs.Contents[FailedRow.Id] = new JobPageContent
        {
            Page = FailedRow with { State = JobPageState.Completed, Error = null, ErrorCode = null },
            Texts = [new PageText("HTML", "html", "<script>alert(1)</script>", true)],
            Links = [new Uri("https://example.org/a")],
            LinkCount = 1,
            Screenshots = ["/files/abc"]
        };
        var cut = Show(Running);

        // Act
        await cut.WaitForElement(".job-page-open", Timeouts.Render).ClickAsync();

        // Assert
        cut.WaitForElement(".code-block", Timeouts.Render);
        cut.FindAll("dialog script").Should().BeEmpty();
        cut.Find("dialog .code-block-pre").TextContent.Should().Contain("<script>alert(1)</script>");
        cut.Markup.Should().Contain("Cut off after");
        cut.Find(".job-links a").GetAttribute("rel").Should().Be("noopener noreferrer");
        cut.Find("img.job-screenshot").GetAttribute("src").Should().Be("/files/abc");
    }

    [Fact]
    public void Given_The_Time_Its_Results_Expire_The_Page_Says_So_Without_An_Update()
    {
        // Arrange
        var job = Ended with { ExpiresAt = _clock.GetUtcNow() + TimeSpan.FromDays(3), IsExpired = false };
        var cut = Show(job);
        cut.WaitForElement(".job-pages", Timeouts.Render);
        _jobs.Answers = shown => shown with { IsExpired = shown.ExpiresAt <= _clock.GetUtcNow() };

        // Act
        _clock.Advance(TimeSpan.FromDays(3) - TimeSpan.FromMinutes(1));
        var isEarly = cut.FindAll(".job-expired").Count > 0;
        PassTimeUntil(() => cut.FindAll(".job-expired").Count > 0, Timeouts.Render);

        // Assert
        isEarly.Should().BeFalse();
        Text(cut, ".job-expired").Should().StartWith("The pages of this job were deleted");
    }

    [Fact]
    public void Given_Results_That_Expire_While_They_Are_Read_The_Page_Still_Says_So()
    {
        // Arrange
        var job = Ended with { ExpiresAt = _clock.GetUtcNow(), IsExpired = false };
        var cut = Show(job);
        cut.WaitForElement(".job-pages", Timeouts.Render);
        _jobs.Answers = shown => shown with { IsExpired = true };

        // Act
        var saysSo = PassTimeUntil(() => cut.FindAll(".job-expired").Count > 0, Timeouts.Render);

        // Assert
        saysSo.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Read_That_Ends_After_The_Page_Is_Gone_Nothing_Waits_For_The_Expiry()
    {
        // Arrange
        var expires = TimeSpan.FromHours(20);
        var read = new TaskCompletionSource<JobDetails?>();
        _jobs.NextReads.Enqueue(read.Task);
        Show(Ended);

        // Act
        await DisposeComponentsAsync();
        read.SetResult(Ended with { ExpiresAt = _clock.GetUtcNow() + expires, IsExpired = false });

        // Assert
        _clock.Waits.Should().NotContain(expires);
    }

    [Fact]
    public async Task Given_An_Open_Sheet_When_The_Job_Expires_It_Says_The_Pages_Were_Deleted()
    {
        // Arrange
        _jobs.Pages.Add(FailedRow);
        _jobs.Contents[FailedRow.Id] = new JobPageContent { Page = FailedRow };
        var job = Ended;
        var cut = Show(job);
        await cut.WaitForElement(".job-page-open", Timeouts.Render).ClickAsync();
        _jobs.Jobs[job.Id] = job with { IsExpired = true };

        // Act
        await PublishAsync(cut, job.Id);

        // Assert
        cut.WaitForAssertion(
            () => cut.Find("dialog[aria-labelledby]").TextContent.Should().Contain("deleted"), Timeouts.Render);
    }

    [Fact]
    public void Given_A_Webhook_Its_Deliveries_Are_Told()
    {
        // Arrange
        _jobs.Deliveries = new DeliveryList(
            [
                new DeliveryRow(
                    2, WebhookEvent.Page, new Uri("https://docs.example/guides/a"), WebhookDeliveryState.Pending, 1,
                    "Answered HTTP 500", JobDetailsFake.Start)
            ],
            240, 3);

        // Act
        var cut = Show(Running with { HasWebhook = true });

        // Assert
        cut.WaitForElement(".job-deliveries", Timeouts.Render);
        Text(cut, ".job-deliveries p").Should().Be("The latest 1 of 240 events. 3 given up.");
        cut.Markup.Should().ContainAll("Page /guides/a", "Answered HTTP 500");
    }

    [Fact]
    public void Given_No_Warning_The_Page_Has_No_Place_For_One()
    {
        // Act
        var cut = Show(Running);

        // Assert
        cut.WaitForElement(".job-pages", Timeouts.Render);
        cut.FindAll(".job-warnings").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Warning_While_It_Runs_It_Shows_As_A_Sentence()
    {
        // Arrange
        var job = Running;
        var cut = Show(job);
        cut.WaitForElement(".job-pages", Timeouts.Render);
        _jobs.Jobs[job.Id] = job with { Warnings = ["1 page was read without the actions."] };

        // Act
        await PublishAsync(cut, job.Id);

        // Assert
        cut.WaitForElement(".job-warnings", Timeouts.Render);
        Text(cut, ".job-warnings").Should().Be("1 page was read without the actions.");
        cut.FindAll(".job-warnings details").Should().BeEmpty();
        Text(cut, "[aria-live=polite]").Should().Be("Warning: 1 page was read without the actions.");
    }

    [Fact]
    public void Given_Many_Warnings_One_Line_Counts_Them_And_Opens_Them()
    {
        // Arrange
        var warnings = Enumerable.Range(1, 40).Select(number => $"Warning {number}.").ToList();

        // Act
        var cut = Show(Ended with { Warnings = warnings });

        // Assert
        cut.WaitForElement(".job-warnings", Timeouts.Render);
        Text(cut, ".job-warnings summary").Should().Be("40 warnings");
        cut.Find(".job-warnings details").HasAttribute("open").Should().BeFalse();
        cut.FindAll(".job-warnings li").Select(item => item.TextContent.Trim()).Should().Equal(warnings);
    }

    [Fact]
    public void Given_An_Expired_Job_Its_Warning_Stays()
    {
        // Act
        var cut = Show(Ended with { IsExpired = true, Warnings = ["1 page was read without the actions."] });

        // Assert
        cut.WaitForElement(".job-expired", Timeouts.Render);
        Text(cut, ".job-warnings").Should().Be("1 page was read without the actions.");
    }

    [Fact]
    public void Given_No_Webhook_No_Deliveries_Are_Shown()
    {
        // Act
        var cut = Show(Running);

        // Assert
        cut.WaitForElement(".job-pages", Timeouts.Render);
        cut.FindAll(".job-deliveries").Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Running_Job_Cancelling_Names_What_Happens_And_Cancels_As_The_Member()
    {
        // Arrange
        var job = Running with { HasWebhook = true };
        var cut = Show(job);
        cut.WaitForElement(".job-progress-words", Timeouts.Render);
        await ButtonNamed(cut, "Cancel job").ClickAsync();
        var description = cut.Find(".dialog-description").TextContent;

        // Act
        await cut.Find(".dialog-footer button[data-variant=destructive]").ClickAsync();

        // Assert
        description.Should().Be(
            "51 pages won't be fetched. No further pages are looked for. The 74 pages already fetched stay readable "
            + "for 24 hours. Its webhook isn't told, and events that still wait for it aren't sent.");
        _jobs.Cancelled.Select(cancel => (cancel.Job, cancel.By.Name)).Should().Equal((job.Id, "Anna Gruber"));
        cut.WaitForAssertion(() => ButtonNamed(cut, "Run again").Should().NotBeNull(), Timeouts.Render);
    }

    [Fact]
    public async Task Given_A_Cancelled_Job_The_Same_Button_Now_Runs_It_Again()
    {
        // Arrange
        var cut = Show(Running);
        cut.WaitForElement(".job-progress-words", Timeouts.Render);
        var button = cut.FindComponents<Button>().Single(found => found.Markup.Contains("Cancel job")).Instance;
        await ButtonNamed(cut, "Cancel job").ClickAsync();

        // Act
        await cut.Find(".dialog-footer button[data-variant=destructive]").ClickAsync();

        // Assert
        cut.WaitForAssertion(
            () => cut.FindComponents<Button>()
                .Single(found => found.Markup.Contains("Run again"))
                .Instance.Should().BeSameAs(button),
            Timeouts.Render);
    }

    [Fact]
    public void Given_A_Job_With_A_Webhook_Its_Landmarks_Have_Names_Of_Their_Own()
    {
        // Arrange
        _jobs.Deliveries = new DeliveryList(
            [new DeliveryRow(1, WebhookEvent.Started, null, WebhookDeliveryState.Delivered, 1, "Delivered", null)],
            1, 0);

        // Act
        var cut = Show(Running with { HasWebhook = true });

        // Assert
        cut.WaitForAssertion(
            () => cut.FindAll(".data-table").Select(table => table.GetAttribute("aria-label"))
                .Should().Equal("Page list", "Delivery list"),
            Timeouts.Render);
    }

    [Fact]
    public void Given_A_Delivery_To_Be_Tried_Again_A_Line_Under_The_Event_Tells_It_For_Phones()
    {
        // Arrange
        var next = JobDetailsFake.Start + TimeSpan.FromMinutes(5.5);
        _jobs.Deliveries = new DeliveryList(
            [new DeliveryRow(1, WebhookEvent.Started, null, WebhookDeliveryState.Pending, 2, "Answered HTTP 503",
                next)],
            1, 0);

        // Act
        var cut = Show(Running with { HasWebhook = true });

        // Assert
        cut.WaitForAssertion(
            () => string.Join(' ', cut.Find(".job-delivery-more").TextContent
                    .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
                .Should().Be("Tries: 2. Answered HTTP 503. Next try: Shortly"),
            Timeouts.Render);
    }

    [Fact]
    public async Task Given_A_Job_Whose_Webhook_Hears_Of_A_Cancel_The_Dialog_Says_So()
    {
        // Arrange
        var cut = Show(Running with { HasWebhook = true, TellsWebhookOfCancel = true });
        cut.WaitForElement(".job-progress-words", Timeouts.Render);

        // Act
        await ButtonNamed(cut, "Cancel job").ClickAsync();

        // Assert
        cut.Find(".dialog-description").TextContent.Should().EndWith(
            "Its webhook is told that the job has completed. Events that still wait for it aren't sent.");
    }

    [Fact]
    public async Task Given_A_Read_That_Fails_After_The_Cancel_The_Dialog_Closes_And_The_Page_Catches_Up()
    {
        // Arrange
        var job = Running;
        var cut = Show(job);
        cut.WaitForElement(".job-progress-words", Timeouts.Render);
        _jobs.FailureAfterCancel = new InvalidOperationException("down");
        await ButtonNamed(cut, "Cancel job").ClickAsync();

        // Act
        await cut.Find(".dialog-footer button[data-variant=destructive]").ClickAsync();
        var open = cut.FindComponent<CancelJobDialog>().Instance.Open;
        var failed = cut.Markup.Contains("The job couldn't be cancelled.");
        _jobs.Failure = null;
        await PublishAsync(cut, job.Id);

        // Assert
        open.Should().BeFalse();
        failed.Should().BeFalse();
        cut.WaitForAssertion(() => ButtonNamed(cut, "Run again").Should().NotBeNull(), Timeouts.Render);
    }

    [Fact]
    public async Task Given_The_Job_Ends_While_The_Cancel_Dialog_Is_Open_The_Dialog_Says_So()
    {
        // Arrange
        var job = Running;
        var cut = Show(job);
        cut.WaitForElement(".job-progress-words", Timeouts.Render);
        await ButtonNamed(cut, "Cancel job").ClickAsync();
        _jobs.Jobs[job.Id] = Ended;

        // Act
        await PublishAsync(cut, job.Id);

        // Assert
        cut.WaitForAssertion(
            () => cut.Find(".dialog-title").TextContent.Should().Be("The job has already ended"), Timeouts.Render);
        cut.FindAll(".dialog-footer button").Should().ContainSingle();
        cut.WaitForAssertion(() => JSInterop.VerifyFocusAsyncInvoke(), Timeouts.Render);
    }

    [Fact]
    public async Task Given_Run_Again_It_Names_What_Is_Reused_And_Starts_Once()
    {
        // Arrange
        var release = new TaskCompletionSource();
        _jobs.HeldRun = release.Task;
        _jobs.Plan = new RunAgainPlan
        {
            Kind = JobKind.Batch,
            Addresses = 128,
            SendsHeaders = true,
            RunsActions = true,
            HasWebhook = true
        };
        var cut = Show(Ended);
        cut.WaitForElement(".job-progress-words", Timeouts.Render);
        await ButtonNamed(cut, "Run again").ClickAsync();
        var description = cut.Find(".dialog-description").TextContent;

        // Act
        var start = cut.Find(".dialog-footer button[data-variant=default]");
        var first = start.ClickAsync();
        await cut.Find(".dialog-footer button[data-variant=default]").ClickAsync();
        release.SetResult();
        await first;

        // Assert
        description.Should().Be(
            "Scrapes the same 128 addresses again, as a new job. Its stored headers are sent and its actions run "
            + "again. Its webhook gets the events again.");
        _jobs.Started.Should().ContainSingle();
        Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith($"/jobs/{_jobs.Result.JobId}");
    }

    [Fact]
    public async Task Given_A_Job_That_Can_Not_Run_Again_The_Dialog_Says_Why_And_Offers_No_Start()
    {
        // Arrange
        _jobs.Plan = RunAgainPlan.Impossible("The addresses of this batch were deleted.");
        var cut = Show(Ended with { IsExpired = true });
        cut.WaitForElement(".job-progress-words", Timeouts.Render);

        // Act
        await ButtonNamed(cut, "Run again").ClickAsync();

        // Assert
        cut.Find(".dialog-body").TextContent.Should().Contain("The addresses of this batch were deleted.");
        cut.FindAll(".dialog-footer button").Select(button => button.TextContent.Trim()).Should().Equal("Close");
    }

    [Fact]
    public async Task Given_Somebody_Who_Has_Gone_On_The_Started_Job_Does_Not_Lead_There()
    {
        // Arrange
        JSInterop.SetupModule(FilterAddress.ModulePath).Setup<bool?>("go", _ => true).SetResult(false);
        var cut = Show(Ended);
        cut.WaitForElement(".job-progress-words", Timeouts.Render);
        var before = Services.GetRequiredService<NavigationManager>().Uri;
        await ButtonNamed(cut, "Run again").ClickAsync();

        // Act
        await cut.Find(".dialog-footer button[data-variant=default]").ClickAsync();

        // Assert
        _jobs.Started.Should().ContainSingle();
        Services.GetRequiredService<NavigationManager>().Uri.Should().Be(before);
    }

    [Fact]
    public async Task Given_Keep_Running_Then_Cancel_Before_The_Answer_Nothing_Is_Cancelled()
    {
        // Arrange
        var cut = Show(Running);
        cut.WaitForElement(".job-progress-words", Timeouts.Render);
        await ButtonNamed(cut, "Cancel job").ClickAsync();
        var cancel = PressOf(cut, ButtonVariant.Destructive);
        await ButtonNamed(cut, "Keep running").ClickAsync();

        // Act
        await cut.InvokeAsync(() => cancel.InvokeAsync());

        // Assert
        _jobs.Cancelled.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Not_Now_Then_Run_Again_Before_The_Answer_Nothing_Starts()
    {
        // Arrange
        var cut = Show(Ended);
        cut.WaitForElement(".job-progress-words", Timeouts.Render);
        await ButtonNamed(cut, "Run again").ClickAsync();
        var start = PressOf(cut, ButtonVariant.Default);
        await ButtonNamed(cut, "Not now").ClickAsync();

        // Act
        await cut.InvokeAsync(() => start.InvokeAsync());

        // Assert
        _jobs.Started.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Another_Job_On_The_Same_Page_It_Is_Read_And_Followed_Instead()
    {
        // Arrange
        var first = Running;
        var second = Running with
        {
            Id = new Guid("0194e000-0000-7000-8000-000000000002"),
            Url = new Uri("https://shop.example/")
        };
        _jobs.Jobs[second.Id] = second;
        var cut = Show(first);
        cut.WaitForElement(".job-progress-words", Timeouts.Render);

        // Act
        await cut.InvokeAsync(() => cut.Instance.SetParametersAsync(ParameterView.FromDictionary(
            new Dictionary<string, object?> { [nameof(JobDetailPage.Id)] = second.Id.ToString() })));
        cut.WaitForAssertion(() => Text(cut, "h1").Should().Be("Crawl of shop.example"), Timeouts.Render);
        var reads = _jobs.Read.Count;
        await PublishAsync(cut, first.Id);
        await PublishAsync(cut, second.Id);

        // Assert
        cut.WaitForAssertion(() => _jobs.Read.Should().HaveCount(reads + 1), Timeouts.Render);
        _jobs.Read[^1].Should().Be(second.Id);
    }

    [Fact]
    public async Task Given_The_Overflow_Menu_The_Job_Id_Can_Be_Copied()
    {
        // Arrange
        var job = Running;
        var cut = Show(job);
        cut.WaitForElement(".job-progress-words", Timeouts.Render);

        // Act
        await cut.FindAll("button").Single(button => button.GetAttribute("aria-label") == "More actions").ClickAsync();
        await cut.Find("[role=menuitem]").ClickAsync();

        // Assert
        JSInterop.Invocations.Should().Contain(call => call.Arguments.Contains(job.Id.ToString()));
    }
}
