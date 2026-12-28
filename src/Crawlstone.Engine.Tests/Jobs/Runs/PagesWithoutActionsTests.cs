using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Requests;
using Crawlstone.Engine.Jobs.Results;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Tests.Jobs.Support;

namespace Crawlstone.Engine.Tests.Jobs.Runs;

// A job says how many of its pages lie on another site than its actions were meant for
public class PagesWithoutActionsTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    private const string OnePage =
        "1 page was read without the job's actions, such as clicks and typing. Those run only on the site that was "
        + "asked for, and never over http when its address is https.";

    private const string TwoPages =
        "2 pages were read without the job's actions, such as clicks and typing. Those run only on the site that was "
        + "asked for, and never over http when its address is https.";

    [Fact]
    public async Task Given_One_Page_Of_Another_Site_The_Job_Says_So()
    {
        // Arrange
        var (site, other) = (NewSite(), NewSite());
        site.Act = Begin;
        site.Links(("/", ["/a", other.Url("/")]));

        // Act
        var job = await RunAsync(ActingCrawl(site));

        // Assert
        job.Completed.Should().Be(3);
        job.Warnings.Should().Equal(OnePage);
        other.Visits.Should().OnlyContain(visit => visit.Browser.Actions.Count == 0);
    }

    [Fact]
    public async Task Given_Several_The_Job_Counts_Them_While_It_Runs_And_After_A_Cancel()
    {
        // Arrange
        var held = new HeldPages(1);
        var (site, other) = (NewSite(), NewSite());
        site.Act = Begin;
        site.Answer = (request, ct) => request.Url.AbsolutePath is "/"
            ? Task.FromResult(ScriptedSite.LinkingPage(request.Url, "/held", other.Url("/a"), other.Url("/b")))
            : held.AnswerAsync(request, ct);
        var id = await StartAsync(ActingCrawl(site));

        // Act
        var running = await WaitForAsync(id, job => job.Completed == 3);
        await Canceller.CancelAsync(id, Member, Ct);
        held.Open();
        var cancelled = await Reader.GetAsync(id, Member, Ct);

        // Assert
        running.Warnings.Should().Equal(TwoPages);
        cancelled.Warnings.Should().Equal(TwoPages);
        cancelled.Status.Should().Be(JobStatus.Cancelled);
    }

    [Fact]
    public async Task Given_Pages_Of_The_Site_Alone_There_Is_No_Warning()
    {
        // Arrange
        var site = NewSite().Links(("/", ["/a", "/b"]));
        site.Act = Begin;

        // Act
        var job = await RunAsync(ActingCrawl(site));

        // Assert
        job.Completed.Should().Be(3);
        job.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Crawl_Without_Actions_There_Is_No_Warning()
    {
        // Arrange
        var site = NewSite().Links(("/", [NewSite().Url("/")]));
        var request = ActingCrawl(site) with
        {
            Scrape = new ScrapeOptions()
        };

        // Act
        var job = await RunAsync(request);

        // Assert
        job.Completed.Should().Be(2);
        job.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Page_That_Is_Tried_Again_It_Counts_Once()
    {
        // Arrange
        var (site, other) = (NewSite(), NewSite());
        site.Act = Begin;
        site.Links(("/", [other.Url("/")]));
        other.Answer = (request, _) => other.Visits.Count == 1
            ? throw new CrawlstoneException(
                new CrawlstoneError(ErrorCode.ConnectionFailed, "The connection broke off."))
            : Task.FromResult(ScriptedSite.PageOf(request.Url));

        // Act
        var job = await RunAsync(ActingCrawl(site));

        // Assert
        other.Visits.Should().HaveCount(2);
        job.Warnings.Should().Equal(OnePage);
    }

    [Fact]
    public async Task Given_A_Page_That_Failed_It_Does_Not_Count()
    {
        // Arrange
        var (site, other) = (NewSite(), NewSite());
        site.Act = Begin;
        site.Links(("/", [other.Url("/")]));
        other.Answer = (_, _) => throw new CrawlstoneException(
            new CrawlstoneError(ErrorCode.TlsFailed, "Broken on purpose."));

        // Act
        var job = await RunAsync(ActingCrawl(site));

        // Assert
        job.Failed.Should().Be(1);
        job.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Two_Addresses_Of_One_Page_Only_The_One_That_Stays_Counts()
    {
        // Arrange
        var (site, other) = (NewSite(), NewSite());
        site.Act = Begin;
        site.Links(("/", [other.Url("/a"), other.Url("/b")]));
        other.Answer = (request, _) => Task.FromResult(LedTo(request, other.Url("/c")));

        // Act
        var job = await RunAsync(ActingCrawl(site) with { Concurrency = 1 });
        var pages = await PagesOfAsync(job.Id);

        // Assert
        pages.Select(page => page.State).Should().Equal(
            JobPageState.Completed, JobPageState.Completed, JobPageState.Skipped);
        job.Warnings.Should().Equal(OnePage);
    }

    [Theory]
    [InlineData(false, OnePage)]
    [InlineData(true, null)]
    public async Task Given_A_Batch_Whose_Page_Led_To_Another_Site_It_Counts_Unless_The_Actions_Ran(
        bool hasActed, string? expected)
    {
        // Arrange
        var (site, other) = (NewSite(), NewSite());
        if (hasActed) site.Act = Begin;
        site.Answer = (request, _) => Task.FromResult(LedTo(request, other.Url("/")));
        var request = Batch(site.Url("/")) with
        {
            Scrape = Clicking()
        };

        // Act
        var id = await StartAsync(request);
        var job = await WaitForEndAsync(id);

        // Assert
        job.Completed.Should().Be(1);
        job.Warnings.SingleOrDefault().Should().Be(expected);
    }

    [Fact]
    public async Task Given_A_File_Of_The_Site_That_Takes_No_Actions_It_Does_Not_Count()
    {
        // Arrange
        var site = NewSite();
        var request = Batch(site.Url("/letter.pdf")) with
        {
            Scrape = Clicking()
        };

        // Act
        var id = await StartAsync(request);
        var job = await WaitForEndAsync(id);

        // Assert
        job.Completed.Should().Be(1);
        job.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Webhook_The_End_Tells_Of_The_Pages_And_The_Start_Does_Not()
    {
        // Arrange
        var receiver = NewReceiver();
        var site = NewSite();
        site.Act = Begin;
        site.Links(("/", [NewSite().Url("/")]));

        // Act
        await StartAsync(ActingCrawl(site) with { Webhook = receiver.Webhook });
        var received = await receiver.WaitForAsync(4, Ct);

        // Assert
        received[0].Json["job"]!["warnings"]!.AsArray().Should().BeEmpty();
        received[3].Json["job"]!["warnings"]!.AsArray().Should().ContainSingle();
    }

    private async Task<JobSummary> RunAsync(CrawlRequest request)
    {
        var id = await StartAsync(request);
        return await WaitForEndAsync(id);
    }

    private static CrawlRequest ActingCrawl(ScriptedSite site) =>
        Crawl(site.Url("/")) with
        {
            Scrape = Clicking(),
            ExternalLinks = true
        };

    private static ScrapeResult LedTo(ScrapeRequest request, string address) =>
        ScriptedSite.PageOf(request.Url) with
        {
            FinalUrl = new Uri(address)
        };
}
