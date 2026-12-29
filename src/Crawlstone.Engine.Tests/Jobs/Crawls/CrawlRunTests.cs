using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Jobs;
using Crawlstone.Engine.Jobs.Crawls;
using Crawlstone.Engine.Jobs.Events;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Jobs.Runs;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Tests.Jobs.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Jobs.Crawls;

public class CrawlRunTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    [Fact]
    public async Task Visits_Every_Page_The_Links_Lead_To_Once()
    {
        // Arrange
        var site = NewSite().Links(
            ("/", ["/a", "/b", "/", "/logo.png", "https://other.example/"]),
            ("/a", ["/b", "/c", "/a#top"]),
            ("/b", ["/", "/a/"]),
            ("/c", ["/a"]));

        // Act
        var id = await StartAsync(Crawl(site.Url("/")));
        var job = await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);
        var ends = await EndsOfAsync(id);

        // Assert
        job.Total.Should().Be(4);
        job.Completed.Should().Be(4);
        job.Status.Should().Be(JobStatus.Completed);
        ends.Should().Equal(typeof(JobCompleted));
        site.Paths.Should().BeEquivalentTo("/", "/a", "/b", "/c");
        pages.Select(page => page.Depth).Should().Equal(0, 1, 1, 2);
        pages.Select(page => page.Ordinal).Should().Equal(1, 2, 3, 4);
    }

    [Fact]
    public async Task Given_Patterns_That_Were_Built_For_The_Crawl_Its_Pages_Use_Them()
    {
        // Arrange
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = async (request, ct) =>
        {
            await held.AnswerAsync(request, ct);
            return ScriptedSite.LinkingPage(request.Url, "/a", "/b");
        };

        var request = Crawl(site.Url("/")) with
        {
            ExcludePaths = ["^/a"]
        };

        var others = request with
        {
            ExcludePaths = ["^/b"]
        };

        var id = await StartAsync(request);
        await held.Arrived.WaitAsync(Ct);

        // Act
        Service<CrawlPatterns>().Of(id, others);
        held.Open();
        await WaitForEndAsync(id);

        // Assert
        site.Paths.Should().Equal("/", "/a");
    }

    [Fact]
    public async Task Given_Many_Pages_That_Find_The_Same_Links_At_Once_The_Limit_Holds_And_None_Comes_Twice()
    {
        // Arrange
        var site = NewSite();
        site.Answer = (request, _) => Task.FromResult(
            ScriptedSite.LinkingPage(request.Url, Enumerable.Range(1, 1_000).Select(number => $"/{number}")));
        var request = Crawl(site.Url("/")) with
        {
            Limit = 250,
            Concurrency = 20
        };

        // Act
        var id = await StartAsync(request);
        var job = await WaitForEndAsync(id);
        var ends = await EndsOfAsync(id);

        // Assert
        job.Total.Should().Be(250);
        job.Completed.Should().Be(250);
        ends.Should().Equal(typeof(JobCompleted));
        site.Paths.Should().HaveCount(250);
        site.Paths.Should().OnlyHaveUniqueItems();
        site.MostAtOnce.Should().BeLessThanOrEqualTo(20);
    }

    [Fact]
    public async Task Given_A_Site_Without_End_The_Crawl_Ends_At_Its_Limit()
    {
        // Arrange
        var site = NewSite();
        site.Answer = (request, _) => Task.FromResult(
            ScriptedSite.LinkingPage(request.Url, $"{request.Url.AbsolutePath.TrimEnd('/')}/{site.Visits.Count}"));

        // Act
        var job = await WaitForEndAsync(await StartAsync(Crawl(site.Url("/")) with { Limit = 30 }));

        // Assert
        job.Completed.Should().Be(30);
        site.Paths.Should().HaveCount(30);
    }

    [Fact]
    public async Task Given_A_Depth_Pages_There_Are_Visited_And_Their_Links_Are_Not()
    {
        // Arrange
        var site = NewSite().Links(("/", ["/1"]), ("/1", ["/2"]), ("/2", ["/3"]), ("/3", ["/4"]));

        // Act
        await WaitForEndAsync(await StartAsync(Crawl(site.Url("/")) with { MaxDepth = 2 }));

        // Assert
        site.Paths.Should().Equal("/", "/1", "/2");
    }

    [Fact]
    public async Task Given_A_Page_First_Seen_On_A_Detour_The_Shorter_Way_Counts()
    {
        // Arrange
        var held = new HeldPages(1);
        var deep = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var site = NewSite();
        string[] Targets(string path) =>
            path switch
            {
                "/" => ["/slow", "/quick"],
                "/quick" => ["/x", "/detour"],
                "/slow" => ["/deep"],
                "/detour" => ["/wait", "/deep"],
                "/deep" => ["/behind"],
                _ => []
            };

        site.Answer = async (request, ct) =>
        {
            var path = request.Url.AbsolutePath;
            if (path is "/slow") await held.AnswerAsync(request, ct);
            if (path is "/deep") deep.TrySetResult();
            if (path is "/wait")
            {
                held.Open();
                await deep.Task.WaitAsync(ct);
            }

            return ScriptedSite.LinkingPage(request.Url, Targets(path));
        };

        // Act
        var id = await StartAsync(Crawl(site.Url("/")) with { MaxDepth = 3, Concurrency = 2 });
        await WaitForEndAsync(id);

        // Assert
        site.Paths.Should().Contain("/behind");
    }

    [Fact]
    public async Task Given_Queries_To_Ignore_The_First_Of_Them_Stands_For_All()
    {
        // Arrange
        var site = NewSite().Links(("/", ["/list?page=1", "/list?page=2", "/list?page=3"]));

        // Act
        await WaitForEndAsync(await StartAsync(Crawl(site.Url("/"))));

        // Assert
        site.Visits.Select(visit => visit.Url.PathAndQuery).Should().Equal("/", "/list?page=1");
    }

    [Fact]
    public async Task Given_Queries_That_Count_Each_Is_A_Page_But_A_Session_Is_Not()
    {
        // Arrange
        var site = NewSite().Links(
            ("/", ["/list?page=1&PHPSESSID=a1", "/list?page=1&PHPSESSID=b2", "/list?page=2&utm_source=x"]));
        var request = Crawl(site.Url("/")) with
        {
            IgnoreQueryParameters = false
        };

        // Act
        await WaitForEndAsync(await StartAsync(request));

        // Assert
        site.Visits.Select(visit => visit.Url.PathAndQuery).Should().BeEquivalentTo(
            "/", "/list?page=1", "/list?page=2");
    }

    [Fact]
    public async Task Given_External_Links_They_Are_One_Hop_And_Get_None_Of_The_Callers_Headers()
    {
        // Arrange
        var other = NewSite().Links(("/", ["/more"]));
        var site = NewSite().Links(("/", ["/a", other.Url("/")]));
        var request = Crawl(site.Url("/")) with
        {
            ExternalLinks = true,
            Scrape = WithSecretHeader()
        };

        // Act
        await WaitForEndAsync(await StartAsync(request));

        // Assert
        other.Paths.Should().Equal("/");
        other.Visits[0].Request.Headers.Should().BeEmpty();
        site.Visits.Should().HaveCount(2);
        site.Visits.Should().OnlyContain(visit => visit.Request.Headers["Authorization"] == Job.Secret);
    }

    [Fact]
    public async Task Given_An_Unprotected_Link_To_A_Secure_Site_It_Gets_None_Of_The_Callers_Headers()
    {
        // Arrange
        var site = NewSite();
        site.Links(("/", [$"http://{site.Host}/plain"]));
        var request = Crawl(site.Url("/")) with
        {
            Scrape = WithSecretHeader()
        };

        // Act
        await WaitForEndAsync(await StartAsync(request));

        // Assert
        site.Visits.Should().HaveCount(2);
        site.Visits[1].Request.Headers.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Two_Pages_That_Lead_To_The_Same_One_Only_The_First_Is_Kept()
    {
        // Arrange
        var site = NewSite();
        site.Answer = (request, _) => Task.FromResult(request.Url.AbsolutePath switch
        {
            "/" => ScriptedSite.LinkingPage(request.Url, "/a", "/b"),
            "/a" or "/b" => ScriptedSite.LinkingPage(request.Url, "/c") with
            {
                FinalUrl = new Uri(site.Url("/c"))
            },
            _ => ScriptedSite.PageOf(request.Url)
        });

        // Act
        var id = await StartAsync(Crawl(site.Url("/")) with { Concurrency = 1 });
        var job = await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Assert
        job.Total.Should().Be(2);
        job.Completed.Should().Be(2);
        site.Paths.Should().Equal("/", "/a", "/b");
        pages[2].ErrorCode.Should().Be("duplicate");
        pages[2].State.Should().Be(JobPageState.Skipped);
        pages[2].ResultBlob.Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Page_That_Leads_Out_Of_The_Crawl_It_Is_Left_Out()
    {
        // Arrange
        var site = NewSite();
        site.Answer = (request, _) => Task.FromResult(request.Url.AbsolutePath is "/"
            ? ScriptedSite.LinkingPage(request.Url, "/a")
            : ScriptedSite.LinkingPage(request.Url, "/b") with
            {
                FinalUrl = new Uri("https://login.example/")
            });

        // Act
        var id = await StartAsync(Crawl(site.Url("/")));
        var job = await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Assert
        job.Total.Should().Be(1);
        site.Paths.Should().Equal("/", "/a");
        pages[1].ErrorCode.Should().Be("out_of_scope");
        pages[1].State.Should().Be(JobPageState.Skipped);
    }

    [Fact]
    public async Task Given_A_Start_That_Moved_To_Another_Host_The_Crawl_Goes_On_There()
    {
        // Arrange
        var moved = NewSite().Links(("/a", []));
        var site = NewSite();
        site.Answer = (request, _) => Task.FromResult(ScriptedSite.PageOf(request.Url) with
        {
            FinalUrl = new Uri(moved.Url("/")),
            DiscoveredLinks = [new Uri(moved.Url("/a")), new Uri(moved.Url("/"))]
        });

        // Act
        var job = await WaitForEndAsync(await StartAsync(Crawl(site.Url("/"))));

        // Assert
        job.Completed.Should().Be(2);
        site.Paths.Should().Equal("/");
        moved.Paths.Should().Equal("/a");
    }

    [Fact]
    public async Task Given_Pages_Closed_By_Robots_They_Are_Left_Out()
    {
        // Arrange
        var site = NewSite();
        site.Answer = (request, _) => request.Url.AbsolutePath is "/closed"
            ? throw Refusal(ErrorCode.RobotsDenied)
            : Task.FromResult(ScriptedSite.LinkingPage(request.Url, "/closed", "/open"));

        // Act
        var id = await StartAsync(Crawl(site.Url("/")));
        var job = await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Assert
        job.Failed.Should().Be(0);
        job.Completed.Should().Be(2);
        job.Status.Should().Be(JobStatus.Completed);
        pages[1].State.Should().Be(JobPageState.Skipped);
        pages[1].ErrorCode.Should().Be("robots_denied");
    }

    [Theory]
    [InlineData(ErrorCode.RobotsDenied, 1)]
    [InlineData(ErrorCode.DnsFailed, 1)]
    [InlineData(ErrorCode.ConnectionFailed, 2)]
    public async Task Given_A_Start_Out_Of_Reach_The_Crawl_Fails_With_Its_Reason(ErrorCode code, int visits)
    {
        // Arrange
        var site = NewSite();
        site.Answer = (_, _) => throw Refusal(code);

        // Act
        var id = await StartAsync(Crawl(site.Url("/")));
        var job = await WaitForEndAsync(id);
        var ends = await EndsOfAsync(id);

        // Assert
        job.Status.Should().Be(JobStatus.Failed);
        job.Error.Should().Be("The site says no.");
        ends.Should().Equal(typeof(JobFailed));
        site.Visits.Should().HaveCount(visits);
    }

    [Fact]
    public async Task Given_A_Delay_One_Page_Comes_After_The_Other_And_A_While_Later()
    {
        // Arrange
        var clock = Service<NetworkClock>();
        var starts = new List<long>();
        var site = NewSite();
        site.Answer = (request, _) =>
        {
            starts.Add(clock.Now);
            return Task.FromResult(ScriptedSite.LinkingPage(request.Url, "/a", "/b"));
        };

        // Act
        var request = Crawl(site.Url("/")) with
        {
            DelayMs = 200,
            Concurrency = 5
        };

        await WaitForEndAsync(await StartAsync(request));

        // Assert
        site.MostAtOnce.Should().Be(1);
        starts.Should().HaveCount(3);
        clock.Provider.GetElapsedTime(starts[0], starts[1]).Should().BeGreaterThan(TimeSpan.FromMilliseconds(190));
        clock.Provider.GetElapsedTime(starts[1], starts[2]).Should().BeGreaterThan(TimeSpan.FromMilliseconds(190));
    }

    [Fact]
    public async Task Given_A_Reason_That_Ends_The_Crawl_Its_Open_Pages_Are_Given_Up()
    {
        // Arrange
        var held = new HeldPages(2);
        var site = NewSite();
        site.Answer = (request, ct) => request.Url.AbsolutePath is "/"
            ? Task.FromResult(ScriptedSite.LinkingPage(request.Url, "/a", "/b", "/c"))
            : held.AnswerAsync(request, ct);

        var id = await StartAsync(Crawl(site.Url("/")) with { Concurrency = 2 });
        await held.Arrived.WaitAsync(Ct);
        var open = await PagesOfAsync(id);

        var outcome = new PageOutcome(ScriptedSite.PageOf(open[1].Url), Error: null, TimeSpan.Zero)
        {
            Findings = new CrawlFindings { Limit = 10, Failure = "It takes too long." }
        };

        // Act
        await Finisher.FinishAsync(id, open[1].Id, outcome, Ct);
        held.Open();
        var job = await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Assert
        job.Completed.Should().Be(2);
        job.Status.Should().Be(JobStatus.Failed);
        job.Error.Should().Be("It takes too long.");
        pages.Select(page => page.State).Should().Equal(
            JobPageState.Completed, JobPageState.Completed, JobPageState.Cancelled, JobPageState.Cancelled);
    }

    [Fact]
    public async Task Given_A_Reason_That_Ends_The_Crawl_A_Page_To_Be_Tried_Again_Is_Given_Up_Too()
    {
        // Arrange
        var held = new HeldPages(1);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var id = await StartAsync(Crawl(site.Url("/")));
        await held.Arrived.WaitAsync(Ct);
        var open = await PagesOfAsync(id);

        var timeout = new CrawlstoneError(ErrorCode.Timeout, "The page didn't come to an end.");
        var outcome = new PageOutcome(Result: null, timeout, TimeSpan.Zero)
        {
            Findings = new CrawlFindings { Limit = 10, Failure = "It takes too long." }
        };

        // Act
        await Finisher.FinishAsync(id, open[0].Id, outcome, Ct);
        held.Open();
        var job = await WaitForEndAsync(id);
        var pages = await PagesOfAsync(id);

        // Assert
        job.Status.Should().Be(JobStatus.Failed);
        pages[0].State.Should().Be(JobPageState.Cancelled);
    }

    [Fact]
    public async Task Given_A_Cancel_On_Another_Instance_While_Links_Are_Added_No_Page_Stays_Open()
    {
        // Arrange
        var site = NewSite();
        var underWay = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        site.Answer = (request, _) =>
        {
            if (site.Visits.Count == 40) underWay.TrySetResult();
            var links = Enumerable.Range(1, 20).Select(number => $"/{site.Visits.Count}/{number}");

            return Task.FromResult(ScriptedSite.LinkingPage(request.Url, links));
        };

        var other = Fixture.Other.Services.GetRequiredService<JobCanceller>();
        var id = await StartAsync(Crawl(site.Url("/")) with { Limit = 10_000, Concurrency = 20 });
        await underWay.Task.WaitAsync(Ct);

        // Act
        var cancelled = await other.CancelAsync(id, Member, Ct);
        var pages = await PagesOfAsync(id);
        var ends = await EndsOfAsync(id);

        // Assert
        cancelled.Status.Should().Be(JobStatus.Cancelled);
        cancelled.Completed.Should().Be(pages.Count(page => page.State == JobPageState.Completed));
        ends.Should().Equal(typeof(JobCancelled));
        pages.Should().NotContain(page =>
            page.State == JobPageState.Pending || page.State == JobPageState.Dispatched);
    }

    private ScrapeOptions WithSecretHeader()
    {
        var headers = new Dictionary<string, string>
        {
            ["Authorization"] = Job.Secret
        };

        return new ScrapeOptions
        {
            Request = new RequestOptions { Headers = headers }
        };
    }

    private static CrawlstoneException Refusal(ErrorCode code) => new(new CrawlstoneError(code, "The site says no."));
}
