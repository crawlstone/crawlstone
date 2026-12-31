using Crawlstone.Components.Jobs;
using Crawlstone.Dashboard.Components.Jobs;
using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Jobs.Views;
using Crawlstone.Tests.Components.Jobs.Support;
using Crawlstone.Tests.Testing.Components;
using Crawlstone.Ui.Forms.Selects;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Tests.Components.Jobs;

public class JobsPageTests : JobsPageTestBase
{
    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    [Fact]
    public void Given_A_Job_It_Links_To_It_By_Its_Name()
    {
        // Arrange
        Jobs.Rows.Add(JobRows.Crawl);

        // Act
        var cut = Render<JobsPage>();

        // Assert
        cut.WaitForAssertion(() => cut.Find(".job-link").TextContent.Trim().Should().Be("docs.example/guide"));
        cut.Find(".job-link").GetAttribute("href").Should().Be($"./jobs/{JobRows.Crawl.Id}");
        cut.Find(".job-start").TextContent.Should().Be("start page");
    }

    [Fact]
    public void Given_A_Batch_Its_Site_Is_Named_As_That_Of_The_First_Page()
    {
        // Arrange
        Jobs.Rows.Add(JobRows.Crawl with
        {
            Kind = JobKind.Batch,
            Url = null,
            Host = "shop.example"
        });

        // Act
        var cut = Render<JobsPage>();

        // Assert
        cut.WaitForAssertion(() => cut.Find(".job-link").TextContent.Trim().Should().Be("shop.example"));
        cut.Find(".job-start").TextContent.Should().Be("first page");
        cut.FindAll(".data-table-body td")[1].TextContent.Trim().Should().Be("Batch scrape");
    }

    [Fact]
    public void Given_A_Job_A_Second_Line_Has_Its_Progress_For_Narrow_Screens()
    {
        // Arrange
        Jobs.Rows.Add(JobRows.Crawl);

        // Act
        var cut = Render<JobsPage>();

        // Assert
        cut.WaitForElement(".job-brief time", Timeouts.Render);
        cut.Find(".job-brief-progress").TextContent.Should().Be("74 of 128");
    }

    [Fact]
    public void Given_A_Job_With_A_Warning_Its_Row_Has_A_Sign_That_Says_It()
    {
        // Arrange
        Jobs.Rows.Add(JobRows.Crawl with { Warning = "2 pages were read without the actions." });

        // Act
        var cut = Render<JobsPage>();

        // Assert
        var sign = cut.WaitForElement(".job-warning", Timeouts.Render);
        sign.GetAttribute("title").Should().Be("2 pages were read without the actions.");
        sign.QuerySelector("[role=img]")!.GetAttribute("aria-label").Should().StartWith("Warning: 2 pages");
    }

    [Fact]
    public void Given_A_Job_Without_A_Warning_Its_Row_Has_No_Sign()
    {
        // Arrange
        Jobs.Rows.Add(JobRows.Crawl);

        // Act
        var cut = Render<JobsPage>();

        // Assert
        cut.WaitForElement(".job-link", Timeouts.Render);
        cut.FindAll(".job-warning").Should().BeEmpty();
    }

    [Fact]
    public void Given_Failed_Pages_The_Progress_Names_Them()
    {
        // Arrange
        Jobs.Rows.Add(JobRows.Crawl);

        // Act
        var cut = Render<JobsPage>();

        // Assert
        cut.WaitForAssertion(() => cut.Find(".job-failed").TextContent.Should().Be("3 failed"));
        cut.Find("[role=progressbar]").GetAttribute("aria-valuetext").Should().Be("74 of 128");
        cut.Markup.Should().Contain("Price monitor");
    }

    [Fact]
    public void Given_A_Job_Without_Pages_It_Shows_No_Bar()
    {
        // Arrange
        Jobs.Rows.Add(JobRows.Crawl with
        {
            Status = JobStatus.Failed,
            Total = 0,
            Done = 0,
            Failed = 0
        });

        // Act
        var cut = Render<JobsPage>();

        // Assert
        cut.WaitForAssertion(() => cut.Find(".job-words").TextContent.Should().Be("No pages"));
        cut.FindAll("[role=progressbar]").Should().BeEmpty();
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(60, 0)]
    public void Given_The_End_Of_Its_Pages_Only_A_Past_One_Says_Expired(int minutes, int marks)
    {
        // Arrange
        Jobs.Rows.Add(JobRows.Crawl with
        {
            Status = JobStatus.Completed,
            ExpiresAt = Clock.GetUtcNow().AddMinutes(minutes)
        });

        // Act
        var cut = Render<JobsPage>();

        // Assert
        cut.WaitForElement(".job-link");
        cut.FindAll(".job-expired").Should().HaveCount(marks);
    }

    [Fact]
    public void Given_No_Job_It_Says_So_And_Offers_An_Api_Key()
    {
        // Act
        var cut = Render<JobsPage>();

        // Assert
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("No crawl or batch scrape has been started yet."));
        cut.Find(".empty-state a").GetAttribute("href").Should().Be("./playground?tab=crawl");
    }

    [Fact]
    public async Task Given_Filters_Without_A_Match_It_Offers_To_Clear_Them()
    {
        // Arrange
        Navigation.NavigateTo("/jobs?status=failed");
        var cut = Render<JobsPage>();
        await cut.WaitForElementAsync(".empty-state button", Timeouts.Render);

        // Act
        await cut.Find(".empty-state button").ClickAsync();

        // Assert
        Navigation.Uri.Should().EndWith("/jobs");
    }

    [Fact]
    public async Task Given_Filters_Just_Cleared_The_Next_One_Does_Not_Bring_Them_Back()
    {
        // Arrange
        var browser = new SlowNavigation("/jobs?status=failed");
        Services.AddSingleton<NavigationManager>(browser);
        var cut = Render<JobsPage>();
        var next = cut
            .FindComponents<Select<string>>()
            .Select(select => select.Instance)
            .Single(select => select.Label == "Type");
        await cut.FindAll("button").First(button => button.TextContent.Trim() == "Clear filters").ClickAsync();

        // Act
        await cut.InvokeAsync(() => next.ValueChanged.InvokeAsync("Crawl"));
        await cut.InvokeAsync(browser.DeliverAll);

        // Assert
        browser.Shown.Should().Be("/jobs?kind=Crawl");
    }

    [Theory]
    [InlineData("status=running", JobStatus.Running, null)]
    [InlineData("status=Cancelled", JobStatus.Cancelled, null)]
    [InlineData("kind=batch", null, JobKind.Batch)]
    [InlineData("status=nonsense&kind=7", null, null)]
    public void Given_A_Query_String_The_List_Is_Asked_For_It(string query, JobStatus? status, JobKind? kind)
    {
        // Arrange
        Navigation.NavigateTo($"/jobs?{query}");

        // Act
        var cut = Render<JobsPage>();

        // Assert
        cut.WaitForAssertion(() => Jobs.Asked.Should().NotBeEmpty());
        Jobs.Asked[^1].Should().Be(new JobRowFilter(Status: status, Kind: kind));
    }

    [Fact]
    public void Given_A_Key_In_The_Link_The_Filter_Shows_Its_Name()
    {
        // Arrange
        var key = new JobKey(new Guid(2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1), "Price monitor");
        Jobs.Keys.Add(key);
        Navigation.NavigateTo($"/jobs?key={key.Id}");

        // Act
        var cut = Render<JobsPage>();

        // Assert
        cut.WaitForAssertion(() => cut.Find("[aria-label='API key'] .select-value").TextContent
            .Should().Be("Price monitor"));
        Jobs.Asked[^1].KeyId.Should().Be(key.Id);
    }

    [Fact]
    public void Given_A_Key_That_Is_Not_There_The_Filter_Says_So()
    {
        // Arrange
        Jobs.Keys.Add(new JobKey(new Guid(2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1), "Price monitor"));
        Navigation.NavigateTo($"/jobs?key={new Guid(3, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1)}");

        // Act
        var cut = Render<JobsPage>();

        // Assert
        cut.WaitForAssertion(() => cut.Find("[aria-label='API key'] .select-value").TextContent
            .Should().Be("Unknown key"));
    }

    [Fact]
    public async Task Given_A_Chosen_Status_The_Address_Holds_It()
    {
        // Arrange
        Navigation.NavigateTo("/jobs");
        var cut = Render<JobsPage>();
        var status = cut.FindComponents<Select<string>>()[0];

        // Act
        await cut.InvokeAsync(() => status.Instance.ValueChanged.InvokeAsync(nameof(JobStatus.Failed)));

        // Assert
        Navigation.Uri.Should().EndWith("/jobs?status=Failed");
        cut.WaitForAssertion(() => Jobs.Asked[^1].Status.Should().Be(JobStatus.Failed));
    }

    [Fact]
    public void Given_A_List_That_Loads_It_Shows_Skeletons()
    {
        // Arrange
        var release = new TaskCompletionSource();
        Jobs.Held = release.Task;

        // Act
        var cut = Render<JobsPage>();

        // Assert
        cut.Find("table").GetAttribute("aria-busy").Should().Be("true");
        release.SetResult();
    }

    [Fact]
    public void Given_A_List_That_Cannot_Be_Read_It_Offers_To_Retry()
    {
        // Arrange
        Jobs.Failure = new InvalidOperationException("The database is away.");

        // Act
        var cut = Render<JobsPage>();

        // Assert
        cut.WaitForAssertion(() => cut.Find(".data-table-message button").TextContent.Should().Contain("Try again"));
    }

    [Fact]
    public async Task Given_New_Jobs_They_Are_Counted_And_The_Rows_Stay()
    {
        // Arrange
        Jobs.Rows.Add(JobRows.Crawl);
        var cut = Render<JobsPage>();
        cut.WaitForElement(".job-link");
        Jobs.Newer = 2;

        // Act
        await cut.InvokeAsync(() =>
        {
            Feed.Publish(new LiveUpdate(LiveTopics.Jobs));
            Clock.Advance(TimeSpan.FromMilliseconds(500));
        });

        // Assert
        cut.WaitForAssertion(
            () => cut.Find("[role=status] button").TextContent.Trim().Should().Be("Show 2 new jobs"),
            Timeouts.Render);
        Jobs.Asked.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Running_Job_Its_Row_Moves_Without_The_List_Loading_Again()
    {
        // Arrange
        Jobs.Rows.Add(JobRows.Crawl);
        var cut = Render<JobsPage>();
        cut.WaitForElement(".job-link");
        Jobs.Rows[0] = JobRows.Crawl with
        {
            Status = JobStatus.Completed,
            Done = 128
        };

        // Act
        await cut.InvokeAsync(() =>
        {
            Feed.Publish(new LiveUpdate(LiveTopics.Jobs));
            Clock.Advance(TimeSpan.FromMilliseconds(500));
        });

        // Assert
        cut.WaitForAssertion(
            () => cut.Find("[role=progressbar]").GetAttribute("aria-valuetext").Should().Be("128 of 128"),
            Timeouts.Render);
        cut.Find(".data-table-body").TextContent.Should().Contain("Completed");
        Jobs.Asked.Should().ContainSingle();
    }
}
