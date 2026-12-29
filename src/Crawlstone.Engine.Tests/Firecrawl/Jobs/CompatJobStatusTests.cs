using System.Text.Json;
using System.Text.Json.Nodes;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Content.Results;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Jobs.Options;
using Crawlstone.Engine.Tests.Firecrawl.Support;
using Crawlstone.Engine.Tests.Infrastructure.Errors.Support;
using Crawlstone.Engine.Tests.Jobs.Support;

namespace Crawlstone.Engine.Tests.Firecrawl.Jobs;

public class CompatJobStatusTests(JobsFixture fixture) : CompatJobsTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Batch_With_A_Failed_Page_The_Total_Leaves_It_Out()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();
        site.Answer = FailOn("/2", ErrorCode.TlsFailed);
        var id = await EndedAsync(Batches, new { urls = site.Urls(3), maxConcurrency = 1 }, key);

        // Act
        var result = await GetAsync($"{Batches}/{id}", key);

        // Assert
        MembersOf(result).Should().BeEquivalentTo(
            "success", "id", "status", "total", "completed", "creditsUsed", "createdAt", "completedAt", "duration",
            "expiresAt", "data");
        Body(result)["status"]!.GetValue<string>().Should().Be("completed");
        Body(result)["total"]!.ToJsonString().Should().Be("2");
        Body(result)["completed"]!.ToJsonString().Should().Be("2");
        Body(result)["creditsUsed"]!.ToJsonString().Should().Be("2");
        SourcesOf(result).Should().Equal(site.Url("/1"), site.Url("/3"));
        Body(result)["data"]![0]!["markdown"]!.GetValue<string>().Should().Be("# /1");
    }

    [Fact]
    public async Task Given_Other_Formats_The_Stored_Page_Of_A_Batch_Has_Each()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();
        site.Answer = (request, _) => Task.FromResult(ScriptedSite.PageOf(request.Url) with
        {
            RawBase64 = [1, 2, 251],
            Links = [new PageLink(site.Url("/a"), "Zirbe")],
            Emails = ["holz@shop.example"],
            PhoneNumbers = ["+43512123456"],
            Attributes = [new PageAttribute("li", "data-id", ["7"])],
            Answer = "Zehn Euro",
            Highlights = "Ein Brett kostet zehn Euro."
        });
        var id = await EndedAsync(Batches, new { urls = site.Urls(1) }, key);

        // Act
        var result = await GetAsync($"{Batches}/{id}", key);

        // Assert
        var page = Body(result)["data"]![0]!;
        page["rawBase64"].Deserialize<byte[]>().Should().Equal(1, 2, 251);
        page["linksWithText"]![0]!["text"]!.GetValue<string>().Should().Be("Zirbe");
        page["emails"]![0]!.GetValue<string>().Should().Be("holz@shop.example");
        page["phoneNumbers"]![0]!.GetValue<string>().Should().Be("+43512123456");
        page["attributes"]![0]!["values"]![0]!.GetValue<string>().Should().Be("7");
        page["answer"]!.GetValue<string>().Should().Be("Zehn Euro");
        page["highlights"]!.GetValue<string>().Should().Be("Ein Brett kostet zehn Euro.");
    }

    [Fact]
    public async Task Given_A_Crawl_That_Runs_The_Status_Is_Scraping_And_No_Next_Shows()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var held = new HeldPages(expected: 1);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var id = await StartedAsync(Crawls, new { url = site.Url("/"), sitemap = "skip" }, key);

        // Act
        var result = await GetAsync($"{Crawls}/{id}", key);
        held.Open();

        // Assert
        Body(result)["status"]!.GetValue<string>().Should().Be("scraping");
        Body(result)["total"]!.GetValue<int>().Should().Be(1);
        Body(result)["completed"]!.GetValue<int>().Should().Be(0);
        Body(result)["data"]!.AsArray().Should().BeEmpty();
        Body(result)["expiresAt"].Should().NotBeNull();
        Body(result)["completedAt"].Should().BeNull();
        Body(result)["next"].Should().BeNull();
    }

    [Fact]
    public async Task Given_A_Crawl_Its_Duration_Grows_Until_It_Ends()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var held = new HeldPages(expected: 1);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var id = await StartedAsync(Crawls, new { url = site.Url("/"), sitemap = "skip" }, key);

        // Act
        Fixture.Clock.Advance(TimeSpan.FromSeconds(2.5));
        var running = await GetAsync($"{Crawls}/{id}", key);
        held.Open();
        await WaitForEndAsync(id);
        Fixture.Clock.Advance(TimeSpan.FromSeconds(2.5));
        var ended = await GetAsync($"{Crawls}/{id}", key);

        // Assert
        Body(running)["duration"]!.GetValue<double>().Should().Be(2.5);
        Body(ended)["duration"]!.GetValue<double>().Should().Be(2.5);
    }

    [Fact]
    public async Task Given_Pages_Read_Without_Their_Actions_The_Status_Warns_Of_Them()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();
        site.Act = Begin;
        site.Links(("/", [NewSite().Url("/a")]));
        var actions = new[] { new { type = "click", selector = "#send" } };
        var body = new
        {
            url = site.Url("/"),
            sitemap = "skip",
            allowExternalLinks = true,
            scrapeOptions = new { actions }
        };
        var id = await EndedAsync(Crawls, body, key);

        // Act
        var result = await GetAsync($"{Crawls}/{id}", key);

        // Assert
        Body(result)["warning"]!.GetValue<string>().Should().StartWith("1 page was read without the job's actions");
    }

    [Fact]
    public async Task Given_A_Crawl_That_Never_Got_Its_Start_The_Status_Is_Failed_And_Says_Why()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();
        site.Answer = FailOn("/", ErrorCode.TlsFailed);
        var id = await EndedAsync(Crawls, new { url = site.Url("/"), sitemap = "skip" }, key);

        // Act
        var result = await GetAsync($"{Crawls}/{id}", key);

        // Assert
        Body(result)["status"]!.GetValue<string>().Should().Be("failed");
        Body(result)["error"]!.GetValue<string>().Should().Be("Broken on purpose.");
        Body(result)["total"]!.GetValue<int>().Should().Be(0);
    }

    [Fact]
    public async Task Given_More_Documents_Than_Fit_Next_Leads_To_Each_Once()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();
        site.Answer = FailOn("/50", ErrorCode.TlsFailed);
        var id = await EndedAsync(Batches, new { urls = site.Urls(202), maxConcurrency = 1 }, key);

        // Act
        var parts = await FollowAsync($"{Batches}/{id}", key);

        // Assert
        parts.Select(part => SourcesOf(part).Count).Should().Equal(100, 100, 1);
        parts.SelectMany(SourcesOf).Should().Equal(site.Urls(202).Where(url => url != site.Url("/50")));
        Body(parts[0])["next"]!.GetValue<string>().Should().StartWith($"http://localhost/v2/batch/scrape/{id}?skip=");
    }

    [Fact]
    public async Task Given_Large_Documents_A_Part_Ends_Early_And_Next_Goes_On()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var large = new string('x', 6_000_000);
        var site = NewSite();
        site.Answer = (request, _) => Task.FromResult(ScriptedSite.PageOf(request.Url, markdown: large));
        var id = await EndedAsync(Batches, new { urls = site.Urls(3), maxConcurrency = 1 }, key);

        // Act
        var parts = await FollowAsync($"{Batches}/{id}", key);

        // Assert
        parts.Select(part => SourcesOf(part).Count).Should().Equal(1, 1, 1);
        parts.SelectMany(SourcesOf).Should().Equal(site.Urls(3));
    }

    [Fact]
    public async Task Given_Exactly_A_Part_Of_Documents_There_Is_No_Next()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();
        site.Answer = FailOn("/101", ErrorCode.TlsFailed);
        var id = await EndedAsync(Batches, new { urls = site.Urls(101) }, key);

        // Act
        var result = await GetAsync($"{Batches}/{id}", key);

        // Assert
        SourcesOf(result).Should().HaveCount(100);
        Body(result)["next"].Should().BeNull();
    }

    [Theory]
    [InlineData("skip=-1")]
    [InlineData("skip=many")]
    [InlineData("skip=99999999999")]
    public async Task Given_A_Broken_Skip_It_Is_Refused(string query)
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var id = await EndedAsync(Batches, new { urls = NewSite().Urls(1) }, key);

        // Act
        var result = await GetAsync($"{Batches}/{id}?{query}", key, 400);

        // Assert
        result.Assert.CompatRefusal("skip");
    }

    [Theory]
    [InlineData("")]
    [InlineData("/errors")]
    public async Task Given_A_Job_Of_Another_Key_It_Does_Not_Exist(string part)
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var other = await IssueKeyAsync(Job.OtherKeyName);
        var id = await EndedAsync(Batches, new { urls = NewSite().Urls(1) }, key);

        // Act
        var stranger = await GetAsync($"{Batches}/{id}{part}", other, 404);
        var unknown = await GetAsync($"{Batches}/{Guid.Empty}{part}", other, 404);

        // Assert
        stranger.Assert.CompatError("NOT_FOUND");
        stranger.ReadAsText().Should().Be(unknown.ReadAsText());
    }

    [Theory]
    [InlineData("")]
    [InlineData("/errors")]
    public async Task Given_A_Batch_The_Crawl_Route_Does_Not_Know_It(string part)
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var id = await EndedAsync(Batches, new { urls = NewSite().Urls(1) }, key);

        // Act
        var result = await GetAsync($"{Crawls}/{id}{part}", key, 404);

        // Assert
        result.Assert.CompatError("NOT_FOUND");
    }

    [Theory]
    [InlineData("")]
    [InlineData("/errors")]
    public async Task Given_An_Expired_Job_It_Is_Gone(string part)
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var id = await EndedAsync(Batches, new { urls = NewSite().Urls(1) }, key);
        Fixture.Clock.Advance(TimeSpan.FromHours(new JobsOptions().RetentionHours));

        // Act
        var result = await GetAsync($"{Batches}/{id}{part}", key, 404);

        // Assert
        result.Assert.CompatError("NOT_FOUND");
    }

    [Fact]
    public async Task Given_An_Id_That_Is_None_The_Answer_Is_404()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);

        // Act
        var result = await GetAsync($"{Crawls}/nonsense", key, 404);

        // Assert
        result.Assert.CompatError("NOT_FOUND");
    }

    private async Task<IReadOnlyList<IScenarioResult>> FollowAsync(string url, IssuedApiKey key)
    {
        var parts = new List<IScenarioResult>();
        JsonNode? next = url;

        while (next is not null)
        {
            var part = await GetAsync(next.GetValue<string>().Replace("http://localhost", ""), key);
            parts.Add(part);
            next = Body(part)["next"];
        }

        return parts;
    }
}
