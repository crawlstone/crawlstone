using Crawlstone.Dashboard.Formats;
using Crawlstone.Components.Activity;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Activity.Summary;
using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Tests.Components.Activity.Support;

namespace Crawlstone.Tests.Components.Activity;

public class ActivityPageTests : ActivityPageTestBase
{
    private DateTimeOffset Hour => Clock.GetUtcNow();

    [Fact]
    public void Given_A_Day_Of_Requests_One_Sentence_Sums_It_Up_Over_A_Chart()
    {
        // Arrange
        Stubbed.Summary = new ActivitySummary(
            [new HourCount(Hour, 97, 3, 0)], TimeSpan.FromMilliseconds(1_200), []);

        // Act
        var cut = Render<ActivityPage>();

        // Assert
        cut.Find(".activity-sentence").TextContent
            .Should().Be("100 requests in the last 24 hours, 3 % failed, median 1.2 s.");
        cut.FindAll(".chart-bar").Should().HaveCount(1);
        cut.FindAll(".chart-tooltip-value").Select(value => value.TextContent).Should().Equal("97", "3", "0");
        cut.FindAll(".chart-table tbody tr").Should().HaveCount(1);
    }

    [Fact]
    public void Given_No_Request_It_Says_So()
    {
        // Act
        var cut = Render<ActivityPage>();

        // Assert
        cut.Find(".empty-state-text").TextContent.Should().Be("No requests in the last 24 hours.");
    }

    [Fact]
    public void Given_A_Quiet_Day_It_Still_Offers_What_To_Start()
    {
        // Act
        var cut = Render<ActivityPage>();

        // Assert
        cut.FindAll(".activity-starts a").Select(link => link.GetAttribute("href"))
            .Should().Equal("./playground", "./playground?tab=search", "./playground?tab=crawl");
        cut.FindAll(".activity-quiet").Select(words => words.TextContent.Trim())
            .Should().Equal("No job is running. Open all jobs", "Nothing failed.");
    }

    [Fact]
    public void Given_Requests_The_Latest_Show_With_Their_Kind()
    {
        // Arrange
        var record = RequestRecords.Numbered(1) with
        {
            Target = "https://docs.example/changelog"
        };

        Log.Records.Add(record);

        // Act
        var cut = Render<ActivityPage>();

        // Assert
        cut.Find(".activity-latest .truncate").TextContent.Should().Be(record.Target);
        cut.Find(".activity-latest .tag").TextContent.Trim().Should().Be(record.Kind.Label);
    }

    [Fact]
    public void Given_A_Summary_That_Loads_It_Shows_Skeletons()
    {
        // Arrange
        var release = new TaskCompletionSource();
        Stubbed.Held = release.Task;

        // Act
        var cut = Render<ActivityPage>();

        // Assert
        cut.Find(".activity").GetAttribute("aria-busy").Should().Be("true");
        release.SetResult();
    }

    [Fact]
    public async Task Given_A_Summary_That_Cannot_Be_Read_Try_Again_Reads_It()
    {
        // Arrange
        Stubbed.Failure = new InvalidOperationException("The database is away.");
        var cut = Render<ActivityPage>();
        Stubbed.Failure = null;

        var offered = cut.Find("button").TextContent.Trim();

        // Act
        await cut.Find("button").ClickAsync();

        // Assert
        offered.Should().Be("Try again");
        cut.Find(".empty-state-text").TextContent.Should().Be("No requests in the last 24 hours.");
    }

    [Fact]
    public void Given_The_Hours_Of_A_Day_The_Ends_Are_Named_As_Parts_And_No_Label_Leaves_The_Chart()
    {
        // Arrange
        var hours = Enumerable.Range(0, 25).Select(number => new HourCount(Hour.AddHours(number), 1, 0, 0));
        Stubbed.Summary = new ActivitySummary([.. hours], null, []);

        // Act
        var cut = Render<ActivityPage>();

        // Assert
        var labels = cut.FindAll(".chart-times span").Select(label => label.TextContent != "").ToList();
        labels.Index().Where(label => label.Item).Select(label => label.Index).Should().Equal(0, 6, 12, 18);
        var parts = cut.FindAll(".chart-table th[scope=row]").Index().Where(row => row.Item.TextContent.Contains("part"));
        parts.Select(row => row.Index).Should().Equal(0, 24);
    }

    [Fact]
    public void Given_Failures_Each_Links_To_The_Filtered_Log()
    {
        // Arrange
        Stubbed.Summary = new ActivitySummary([], null, [new FailureGroup("timeout", "shop.example", 4)]);

        // Act
        var cut = Render<ActivityPage>();

        // Assert
        cut.Find(".activity-failures a").GetAttribute("href")
            .Should().Be("./request-log?range=24h&outcome=failed&error=timeout&host=shop.example");
    }

    [Fact]
    public void Given_Failures_Without_A_Host_Their_Link_Asks_For_Those_Alone()
    {
        // Arrange
        Stubbed.Summary = new ActivitySummary([], null, [new FailureGroup("timeout", null, 4)]);

        // Act
        var cut = Render<ActivityPage>();

        // Assert
        cut.Find(".activity-failures a").GetAttribute("href")
            .Should().Be("./request-log?range=24h&outcome=failed&error=timeout&nohost=true");
    }

    [Fact]
    public void Given_A_Running_Job_And_An_Outage_Both_Show()
    {
        // Arrange
        var job = new RunningJob(Guid.CreateVersion7(Hour), RequestKind.Crawl, "docs.example", 74, 128);
        Stubbed.Jobs = [job];
        Stubbed.Notices = [new ActivityNotice("All proxies are unavailable.", "/proxies", "Open proxies")];

        // Act
        var cut = Render<ActivityPage>();

        // Assert
        cut.Find(".activity-jobs").TextContent.Should().Contain("74 of 128 pages");
        cut.Find(".activity-jobs a").GetAttribute("href").Should().Be($"./jobs/{job.Id}");
        cut.Find(".activity-notice a").GetAttribute("href").Should().Be("/proxies");
    }

    [Fact]
    public async Task Given_A_Job_Update_The_Jobs_Are_Read_Again()
    {
        // Arrange
        var cut = Render<ActivityPage>();
        Stubbed.Jobs = [new RunningJob(Guid.CreateVersion7(Hour), RequestKind.Batch, null, 1, 2)];

        // Act
        Feed.Publish(new LiveUpdate(LiveTopics.Jobs));
        await cut.InvokeAsync(() => Clock.Advance(TimeSpan.FromMilliseconds(500)));

        // Assert
        cut.WaitForAssertion(() => cut.Find(".activity-jobs").TextContent.Should().Contain("1 of 2 pages"));
    }

    [Fact]
    public void Given_The_Last_Update_Of_A_Job_Could_Not_Be_Read_At_First_The_Job_Still_Goes()
    {
        // Arrange
        Stubbed.Jobs = [new RunningJob(Guid.CreateVersion7(Hour), RequestKind.Batch, null, 1, 2)];
        var cut = Render<ActivityPage>();
        var before = cut.FindAll(".activity-jobs").Count;
        Stubbed.Jobs = [];
        Stubbed.NextJobFailures.Enqueue(new TimeoutException());

        // Act
        Feed.Publish(new LiveUpdate(LiveTopics.Jobs));
        var isGone = PassTimeUntil(() => cut.FindAll(".activity-jobs").Count == 0);

        // Assert
        before.Should().Be(1);
        isGone.Should().BeTrue();
        Stubbed.NextJobFailures.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Job_Update_The_Requests_Of_The_Day_Are_Not_Counted_Again()
    {
        // Arrange
        var cut = Render<ActivityPage>();
        Stubbed.Jobs = [new RunningJob(Guid.CreateVersion7(Hour), RequestKind.Batch, null, 1, 2)];

        // Act
        Feed.Publish(new LiveUpdate(LiveTopics.Jobs));
        await cut.InvokeAsync(() => Clock.Advance(TimeSpan.FromMilliseconds(500)));
        await cut.WaitForElementAsync(".activity-jobs", Timeouts.Render);

        // Assert
        Stubbed.SummaryReads.Should().Be(1);
    }

    [Fact]
    public async Task Given_A_Request_The_Summary_Is_Read_Again_After_A_While()
    {
        // Arrange
        var cut = Render<ActivityPage>();
        Stubbed.Summary = new ActivitySummary([new HourCount(Hour, 1, 0, 0)], null, []);

        // Act
        Feed.Publish(new LiveUpdate(LiveTopics.Requests));
        await cut.InvokeAsync(() => Clock.Advance(TimeSpan.FromSeconds(15)));

        // Assert
        await cut.WaitForElementAsync(".activity-sentence", Timeouts.Render);
        Stubbed.SummaryReads.Should().Be(2);
    }

    // A retry's timer is set once its read has failed, at a moment the test can't see: time passes a step at a time
    private bool PassTimeUntil(Func<bool> isThere) =>
        SpinWait.SpinUntil(
            () =>
            {
                if (isThere()) return true;

                Clock.Advance(TimeSpan.FromSeconds(1));
                return false;
            },
            Timeouts.Render);
}
